using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Chat;
using NetBanana.Connections;
using NetBanana.Factory;
using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Replay;
using NetBanana.Sync;

namespace NetBanana.RPC
{
    internal sealed class RPCMapper : IService
    {
        private const string HARMONY_ID = "NetBanana.RPC";

        public bool IsPersistance => false;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private SnapshotTaker SnapshotTaker => ServiceProvider.Instance.GetService<SnapshotTaker>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private PacketSender PacketSender => ServiceProvider.Instance.GetService<PacketSender>();
        private NetFieldsCache NetFieldsCache => ServiceProvider.Instance.GetService<NetFieldsCache>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();

        private static readonly HashSet<MethodBase> patchedMethods = new HashSet<MethodBase>();
        private static Harmony harmony;

        private readonly Dictionary<MethodBase, RPCDescriptor> descriptorByMethod;
        private readonly Dictionary<(Type type, uint rpcID), RPCDescriptor> descriptorByTypeAndID;
        private readonly HashSet<Type> registeredTypes;
        private readonly Dictionary<(uint rootID, uint rpcID), uint> nextCallIDByRootAndRPC;
        private readonly Dictionary<(int authorClientID, uint rootID, uint rpcID), uint> lastSortableCallIDByKey;
        private readonly RPCInvocationAssembler assembler;
        private readonly List<ReplicationMessage> outgoingMessagesBuffer;
        private readonly List<Peer> audienceBuffer;
        private InvocationToken pendingToken;
        private bool hasPendingToken;

        public RPCMapper()
        {
            descriptorByMethod = new Dictionary<MethodBase, RPCDescriptor>();
            descriptorByTypeAndID = new Dictionary<(Type type, uint rpcID), RPCDescriptor>();
            registeredTypes = new HashSet<Type>();
            nextCallIDByRootAndRPC = new Dictionary<(uint rootID, uint rpcID), uint>();
            lastSortableCallIDByKey = new Dictionary<(int authorClientID, uint rootID, uint rpcID), uint>();
            assembler = new RPCInvocationAssembler();
            outgoingMessagesBuffer = new List<ReplicationMessage>();
            audienceBuffer = new List<Peer>();

            if (harmony == null)
                harmony = new Harmony(HARMONY_ID);
        }

        public void RegisterType(Type type)
        {
            if (!registeredTypes.Add(type))
                return;

            Type currentType = type;

            while (currentType != null && currentType != typeof(object))
            {
                MethodInfo[] methods = currentType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

                for (int i = 0; i < methods.Length; i++)
                {
                    RPCAttribute attribute = methods[i].GetCustomAttribute<RPCAttribute>();

                    if (attribute != null)
                        RegisterMethod(type, methods[i], attribute);
                }

                currentType = currentType.BaseType;
            }
        }

        public bool OnLocalInvocation(object instance, MethodBase method, object[] arguments)
        {
            if (hasPendingToken && ReferenceEquals(pendingToken.instance, instance) && pendingToken.method == method)
            {
                InvocationToken token = pendingToken;
                hasPendingToken = false;

                if (token.shouldMirror)
                    SendCall(token.rootID, token.descriptor, arguments, true);

                return true;
            }

            if (!descriptorByMethod.TryGetValue(method, out RPCDescriptor descriptor))
                return true;

            if (!NetworkService.IsRunning || !NetworkFactory.TryGetNetworkID(instance, out uint rootID))
                return true;

            PeerRole localRole = NetworkAuthority.LocalRole;

            if (localRole == PeerRole.ReplayViewer)
                return false;

            if (NetworkAuthority.IsLocalAuthority(rootID))
            {
                if (descriptor.Target == RPCTarget.Everyone)
                    SendCall(rootID, descriptor, arguments, true);

                return true;
            }

            if (localRole == PeerRole.Spectator && descriptor.Method.DeclaringType != typeof(NetworkChat))
                return false;

            SendCall(rootID, descriptor, arguments, false);
            return false;
        }

        public void OnReplicationReceived(ReplicationMessage message, float now)
        {
            if (!assembler.TryAdd(message, now, out RPCInvocationAssembler.PendingCall call))
                return;

            Dispatch(call);
        }

        public void Tick(float now)
        {
            assembler.Expire(now, NetworkService.Settings.SimpleRPCSeconds);
        }

        public void ForgetClient(int clientID)
        {
            assembler.ForgetAuthor(clientID);
        }

        private void RegisterMethod(Type type, MethodInfo method, RPCAttribute attribute)
        {
            ValidateMethod(type, method, attribute);

            ParameterInfo[] parameters = method.GetParameters();
            Type[] parameterTypes = new Type[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                parameterTypes[i] = parameters[i].ParameterType;
            }

            RPCDescriptor descriptor = new RPCDescriptor(method, attribute.ID, attribute.Target, attribute.Metadata, parameterTypes);

            if (descriptorByTypeAndID.TryGetValue((type, attribute.ID), out RPCDescriptor existing) && existing.Method != method)
                throw new DuplicateRPCIDException($"[RPC({attribute.ID})] is used by {existing.Method.DeclaringType.Name}.{existing.Method.Name} and {method.DeclaringType.Name}.{method.Name}");

            descriptorByTypeAndID[(type, attribute.ID)] = descriptor;
            descriptorByMethod[method] = descriptor;

            if (!patchedMethods.Add(method))
                return;

            HarmonyMethod prefix = new HarmonyMethod(typeof(RPCHarmonyPatch).GetMethod(nameof(RPCHarmonyPatch.Prefix)));
            harmony.Patch(method, prefix: prefix);
        }

        private void ValidateMethod(Type type, MethodInfo method, RPCAttribute attribute)
        {
            string methodName = $"{method.DeclaringType.Name}.{method.Name}";

            if (method.IsStatic)
                throw new UnsupportedRPCSignatureException($"{methodName} is static; RPCs must be instance methods of a network root");

            if (method.ReturnType != typeof(void))
                throw new UnsupportedRPCSignatureException($"{methodName} must return void");

            if (method.IsGenericMethod || method.DeclaringType.IsGenericType)
                throw new UnsupportedRPCSignatureException($"{methodName} cannot be generic");

            if ((attribute.Metadata & PacketMetadata.Acknowledge) != 0)
                throw new UnsupportedRPCSignatureException($"{methodName} cannot use the Acknowledge flag");

            if ((method.MethodImplementationFlags & MethodImplAttributes.NoInlining) == 0)
                throw new RPCMethodInlinableException($"{methodName} needs [MethodImpl(MethodImplOptions.NoInlining)] so Harmony can patch every call");

            ParameterInfo[] parameters = method.GetParameters();

            for (int i = 0; i < parameters.Length; i++)
            {
                Type parameterType = parameters[i].ParameterType;

                if (parameterType.IsByRef || parameters[i].IsOut)
                    throw new UnsupportedRPCSignatureException($"{methodName} parameter {parameters[i].Name} is ref/out/in");

                if (parameterType.GetCustomAttribute<NetworkObjectAttribute>() != null)
                    throw new UnsupportedRPCSignatureException($"{methodName} parameter {parameters[i].Name} is a network object; pass its network id");

                NetFieldsCache.Validate(parameterType);
            }
        }

        private void SendCall(uint rootID, RPCDescriptor descriptor, object[] arguments, bool isMirror)
        {
            (uint rootID, uint rpcID) callKey = (rootID, descriptor.ID);
            nextCallIDByRootAndRPC.TryGetValue(callKey, out uint callID);
            nextCallIDByRootAndRPC[callKey] = callID + 1;

            bool isEncrypted = (descriptor.Metadata & PacketMetadata.Encrypted) != 0;
            DeliveryTier tier = descriptor.Tier;
            DeliveryTier messageTier = tier == DeliveryTier.Critical ? DeliveryTier.Critical : (descriptor.IsImportant ? DeliveryTier.ImportantSortable : DeliveryTier.Simple);
            PacketMetadata messageMetadata = NetworkPacket.MetadataOf(messageTier, isEncrypted);

            outgoingMessagesBuffer.Clear();

            for (int i = 0; i < arguments.Length; i++)
            {
                uint[] argumentPrefix = new uint[] { rootID, SyncPath.RPC_SEGMENT, descriptor.ID, callID, (uint)i };
                SnapshotTaker.RootSnapshot.CollectValue(argumentPrefix, arguments[i], descriptor.ParameterTypes[i], messageMetadata, outgoingMessagesBuffer);
            }

            uint[] markerPath = new uint[] { rootID, SyncPath.RPC_SEGMENT, descriptor.ID, callID };
            outgoingMessagesBuffer.Add(new ReplicationMessage(markerPath, outgoingMessagesBuffer.Count, typeof(int), messageMetadata, 0));

            CollectCallAudience(rootID, isMirror, audienceBuffer);
            int authorClientID = NetworkAuthority.LocalClientID;

            for (int i = 0; i < outgoingMessagesBuffer.Count; i++)
            {
                for (int j = 0; j < audienceBuffer.Count; j++)
                {
                    PacketSender.SendReplication(audienceBuffer[j], outgoingMessagesBuffer[i], authorClientID);
                }

                if (isMirror)
                    ReplayRecorder.RecordSent(outgoingMessagesBuffer[i], authorClientID, NetworkService.Now);
            }
        }

        private void CollectCallAudience(uint rootID, bool isMirror, List<Peer> peers)
        {
            PeerRegistry.CollectAdmitted(peers);

            if (!NetworkAuthority.IsServer)
                return;

            if (isMirror)
            {
                if (SnapshotTaker.IsOwnerOnly(rootID))
                    KeepOnly(peers, NetworkAuthority.OwnerOf(rootID));

                return;
            }

            KeepOnly(peers, NetworkAuthority.AuthorityClientOf(rootID));
        }

        private static void KeepOnly(List<Peer> peers, int clientID)
        {

            for (int i = peers.Count - 1; i >= 0; i--)
            {
                if (peers[i].ClientID != clientID)
                    peers.RemoveAt(i);
            }
        }

        private void Dispatch(RPCInvocationAssembler.PendingCall call)
        {
            if (!NetworkFactory.TryGetModel(call.RootID, out object instance))
            {
                NetBananaConsole.Warning($"RPC {call.RPCID} for unknown root {call.RootID} dropped");
                return;
            }

            if (!descriptorByTypeAndID.TryGetValue((instance.GetType(), call.RPCID), out RPCDescriptor descriptor))
            {
                NetBananaConsole.Warning($"{instance.GetType().Name} has no RPC {call.RPCID}");
                return;
            }

            int authorityClientID = NetworkAuthority.AuthorityClientOf(call.RootID);
            bool isMirror = call.AuthorClientID == authorityClientID;
            bool isLocalAuthority = NetworkAuthority.IsLocalAuthority(call.RootID);
            bool shouldMirror;

            if (NetworkAuthority.LocalRole == PeerRole.ReplayViewer)
            {
                if (!isMirror)
                    return;

                shouldMirror = false;
            }
            else if (isMirror && !isLocalAuthority)
            {
                shouldMirror = false;
            }
            else if (!isMirror && isLocalAuthority)
            {
                if (IsSpectator(call.AuthorClientID) && descriptor.Method.DeclaringType != typeof(NetworkChat))
                {
                    NetBananaConsole.Warning($"Spectator {call.AuthorClientID} cannot call {descriptor.Method.Name}");
                    return;
                }

                shouldMirror = descriptor.Target == RPCTarget.Everyone;
            }
            else
            {
                NetBananaConsole.Warning($"RPC {descriptor.Method.Name} from client {call.AuthorClientID} dropped: authority is {authorityClientID}");
                return;
            }

            if (descriptor.Tier == DeliveryTier.Sortable && !IsNewestSortableCall(call))
                return;

            object[] arguments = assembler.BuildArguments(call, descriptor.ParameterTypes, SnapshotTaker.ReplicationBinder);

            if (isMirror)
                RecordExecutedCall(call);

            pendingToken = new InvocationToken(instance, descriptor.Method, call.RootID, descriptor, shouldMirror);
            hasPendingToken = true;
            NetworkAuthority.PushInvokingClient(call.AuthorClientID);

            try
            {
                descriptor.Method.Invoke(instance, arguments);
            }
            finally
            {
                NetworkAuthority.PopInvokingClient();
                hasPendingToken = false;
            }
        }

        private void RecordExecutedCall(RPCInvocationAssembler.PendingCall call)
        {
            for (int i = 0; i < call.ArgumentMessages.Count; i++)
            {
                ReplayRecorder.RecordExecuted(call.ArgumentMessages[i], NetworkService.Now);
            }

            uint[] markerPath = new uint[] { call.RootID, SyncPath.RPC_SEGMENT, call.RPCID, call.CallID };
            ReplayRecorder.RecordExecuted(new ReplicationMessage(markerPath, call.ArgumentMessages.Count, PacketMetadata.ImportantSortable,
                call.AuthorClientID, 0, -1), NetworkService.Now);
        }

        private bool IsNewestSortableCall(RPCInvocationAssembler.PendingCall call)
        {
            (int authorClientID, uint rootID, uint rpcID) key = (call.AuthorClientID, call.RootID, call.RPCID);

            if (lastSortableCallIDByKey.TryGetValue(key, out uint lastCallID) && call.CallID <= lastCallID)
                return false;

            lastSortableCallIDByKey[key] = call.CallID;
            return true;
        }

        private bool IsSpectator(int clientID)
        {
            return PeerRegistry.TryGetByClient(clientID, out Peer peer) && peer.Role == PeerRole.Spectator;
        }

        private readonly struct InvocationToken
        {
            public readonly object instance;
            public readonly MethodBase method;
            public readonly uint rootID;
            public readonly RPCDescriptor descriptor;
            public readonly bool shouldMirror;

            public InvocationToken(object instance, MethodBase method, uint rootID, RPCDescriptor descriptor, bool shouldMirror)
            {
                this.instance = instance;
                this.method = method;
                this.rootID = rootID;
                this.descriptor = descriptor;
                this.shouldMirror = shouldMirror;
            }
        }
    }
}
