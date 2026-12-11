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
        private NetMethodsCache NetMethodsCache => ServiceProvider.Instance.GetService<NetMethodsCache>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();

        private static Harmony harmony;

        private readonly Dictionary<(int authorClientID, uint rootID, uint rpcID), uint> lastSortableCallIDByKey;
        private readonly List<(int authorClientID, uint rootID, uint rpcID)> forgottenKeysBuffer;
        private readonly RPCInvocationAssembler assembler;
        private readonly List<ReplicationMessage> outgoingMessagesBuffer;
        private readonly List<Peer> audienceBuffer;
        private uint nextCallID;
        private InvocationToken pendingToken;
        private bool hasPendingToken;

        public RPCMapper()
        {
            lastSortableCallIDByKey = new Dictionary<(int authorClientID, uint rootID, uint rpcID), uint>();
            forgottenKeysBuffer = new List<(int authorClientID, uint rootID, uint rpcID)>();
            assembler = new RPCInvocationAssembler();

            outgoingMessagesBuffer = new List<ReplicationMessage>();
            audienceBuffer = new List<Peer>();
            nextCallID = 0;

            if (harmony == null)
                harmony = new Harmony(HARMONY_ID);
        }

        public void PatchRPCs(Type rootType)
        {
            IReadOnlyList<RPCData> rpcs = NetMethodsCache.GetRPCs(rootType);

            for (int i = 0; i < rpcs.Count; i++)
            {
                if (IsPatched(rpcs[i].Method))
                    continue;

                HarmonyMethod prefix = new HarmonyMethod(typeof(RPCHarmonyPatch).GetMethod(nameof(RPCHarmonyPatch.Prefix)));
                harmony.Patch(rpcs[i].Method, prefix: prefix);
            }
        }

        public bool OnLocalInvocation(object instance, MethodBase method, object[] arguments)
        {
            if (hasPendingToken && ReferenceEquals(pendingToken.instance, instance) && pendingToken.method == method)
            {
                InvocationToken token = pendingToken;
                hasPendingToken = false;

                if (token.shouldMirror)
                    SendCall(token.rootID, token.rpc, arguments, true);

                return true;
            }

            if (!NetworkService.IsRunning || !NetworkFactory.TryGetNetworkID(instance, out uint rootID))
                return true;

            if (!NetMethodsCache.TryGetRPC(instance.GetType(), method, out RPCData rpc))
                return true;

            PeerRole localRole = NetworkAuthority.LocalRole;

            if (localRole == PeerRole.ReplayViewer)
                return false;

            if (NetworkAuthority.IsLocalAuthority(rootID))
            {
                if (rpc.Target == RPCTarget.Everyone)
                    SendCall(rootID, rpc, arguments, true);

                return true;
            }

            if (localRole == PeerRole.Spectator && rpc.Method.DeclaringType != typeof(NetworkChat))
                return false;

            SendCall(rootID, rpc, arguments, false);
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
            forgottenKeysBuffer.Clear();

            foreach ((int authorClientID, uint rootID, uint rpcID) key in lastSortableCallIDByKey.Keys)
            {
                if (key.authorClientID == clientID)
                    forgottenKeysBuffer.Add(key);
            }

            for (int i = 0; i < forgottenKeysBuffer.Count; i++)
            {
                lastSortableCallIDByKey.Remove(forgottenKeysBuffer[i]);
            }
        }

        private static bool IsPatched(MethodBase method)
        {
            Patches patches = Harmony.GetPatchInfo(method);

            if (patches == null)
                return false;

            foreach (string owner in patches.Owners)
            {
                if (owner == HARMONY_ID)
                    return true;
            }

            return false;
        }

        private void SendCall(uint rootID, RPCData rpc, object[] arguments, bool isMirror)
        {
            uint callID = nextCallID;
            nextCallID++;

            bool isEncrypted = (rpc.Metadata & PacketMetadata.Encrypted) != 0;
            PacketMetadata messageMetadata = NetworkPacket.MetadataOf(rpc.Tier, isEncrypted);

            outgoingMessagesBuffer.Clear();

            for (int i = 0; i < arguments.Length; i++)
            {
                uint[] argumentPath = new uint[] { rootID, SyncPath.RPC_SEGMENT, rpc.ID, callID, (uint)i };
                outgoingMessagesBuffer.Add(new ReplicationMessage(argumentPath, arguments[i], rpc.ParameterTypes[i], messageMetadata, 0));
            }

            uint[] markerPath = new uint[] { rootID, SyncPath.RPC_SEGMENT, rpc.ID, callID };
            outgoingMessagesBuffer.Add(new ReplicationMessage(markerPath, arguments.Length, typeof(int), messageMetadata, 0));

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

            if (!NetMethodsCache.TryGetRPC(instance.GetType(), call.RPCID, out RPCData rpc))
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
                if (IsSpectator(call.AuthorClientID) && rpc.Method.DeclaringType != typeof(NetworkChat))
                {
                    NetBananaConsole.Warning($"Spectator {call.AuthorClientID} cannot call {rpc.Method.Name}");
                    return;
                }

                shouldMirror = rpc.Target == RPCTarget.Everyone;
            }
            else
            {
                NetBananaConsole.Warning($"RPC {rpc.Method.Name} from client {call.AuthorClientID} dropped: authority is {authorityClientID}");
                return;
            }

            if (rpc.Tier == DeliveryTier.Sortable && !IsNewestSortableCall(call))
                return;

            if (!assembler.TryBuildArguments(call, rpc.ParameterTypes, out object[] arguments))
                return;

            if (isMirror)
                RecordExecutedCall(call);

            pendingToken = new InvocationToken(instance, rpc.Method, call.RootID, rpc, shouldMirror);
            hasPendingToken = true;
            NetworkAuthority.PushInvokingClient(call.AuthorClientID);

            try
            {
                rpc.Method.Invoke(instance, arguments);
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

            ReplayRecorder.RecordExecuted(call.MarkerMessage, NetworkService.Now);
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
            public readonly RPCData rpc;
            public readonly bool shouldMirror;

            public InvocationToken(object instance, MethodBase method, uint rootID, RPCData rpc, bool shouldMirror)
            {
                this.instance = instance;
                this.method = method;
                this.rootID = rootID;
                this.rpc = rpc;
                this.shouldMirror = shouldMirror;
            }
        }
    }
}
