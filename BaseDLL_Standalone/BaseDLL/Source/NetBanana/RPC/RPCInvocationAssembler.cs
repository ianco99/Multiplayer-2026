using System;
using System.Collections.Generic;
using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Sync;

namespace NetBanana.RPC
{
    internal sealed class RPCInvocationAssembler
    {
        public const int ROOT_INDEX = 0;
        public const int RPC_ID_INDEX = 2;
        public const int CALL_ID_INDEX = 3;
        public const int ARGUMENT_INDEX = 4;
        public const int MARKER_PATH_LENGTH = 4;
        public const int ARGUMENT_PATH_LENGTH = 5;
        private const int NOT_RECEIVED = -1;

        private readonly Dictionary<(int authorClientID, uint rootID, uint rpcID, uint callID), PendingCall> callByKey;
        private readonly List<(int authorClientID, uint rootID, uint rpcID, uint callID)> expiredKeysBuffer;

        public RPCInvocationAssembler()
        {
            callByKey = new Dictionary<(int authorClientID, uint rootID, uint rpcID, uint callID), PendingCall>();
            expiredKeysBuffer = new List<(int authorClientID, uint rootID, uint rpcID, uint callID)>();
        }

        public bool TryAdd(ReplicationMessage message, float now, out PendingCall completedCall)
        {
            completedCall = null;
            uint[] path = message.Path;

            if (path.Length != MARKER_PATH_LENGTH && path.Length != ARGUMENT_PATH_LENGTH)
            {
                NetBananaConsole.Warning($"RPC message with a {path.Length}-segment path ignored; RPC arguments are single primitive messages");
                return false;
            }

            (int authorClientID, uint rootID, uint rpcID, uint callID) key = (message.AuthorClientID, path[ROOT_INDEX], path[RPC_ID_INDEX], path[CALL_ID_INDEX]);

            if (!callByKey.TryGetValue(key, out PendingCall call))
            {
                DeliveryTier tier = NetworkPacket.ResolveTier(message.Metadata);
                bool isImportant = tier != DeliveryTier.Simple && tier != DeliveryTier.Sortable;
                call = new PendingCall(key.authorClientID, key.rootID, key.rpcID, key.callID, now, isImportant);
                callByKey.Add(key, call);
            }

            if (path.Length == MARKER_PATH_LENGTH)
                call.SetMarker(message);
            else
                call.AddArgumentMessage(message);

            if (!call.IsComplete)
                return false;

            callByKey.Remove(key);
            completedCall = call;
            return true;
        }

        public void Expire(float now, float simpleCallSeconds)
        {
            expiredKeysBuffer.Clear();

            foreach (KeyValuePair<(int authorClientID, uint rootID, uint rpcID, uint callID), PendingCall> pending in callByKey)
            {
                if (!pending.Value.IsImportant && now - pending.Value.FirstReceivedTime > simpleCallSeconds)
                    expiredKeysBuffer.Add(pending.Key);
            }

            for (int i = 0; i < expiredKeysBuffer.Count; i++)
            {
                callByKey.Remove(expiredKeysBuffer[i]);
            }
        }

        public void ForgetAuthor(int authorClientID)
        {
            expiredKeysBuffer.Clear();

            foreach ((int authorClientID, uint rootID, uint rpcID, uint callID) key in callByKey.Keys)
            {
                if (key.authorClientID == authorClientID)
                    expiredKeysBuffer.Add(key);
            }

            for (int i = 0; i < expiredKeysBuffer.Count; i++)
            {
                callByKey.Remove(expiredKeysBuffer[i]);
            }
        }

        public bool TryBuildArguments(PendingCall call, Type[] parameterTypes, out object[] arguments)
        {
            arguments = new object[parameterTypes.Length];

            if (call.ArgumentMessages.Count != parameterTypes.Length)
            {
                NetBananaConsole.Warning($"RPC {call.RPCID} on root {call.RootID} brought {call.ArgumentMessages.Count} arguments; the method takes {parameterTypes.Length}");
                return false;
            }

            for (int i = 0; i < call.ArgumentMessages.Count; i++)
            {
                ReplicationMessage message = call.ArgumentMessages[i];
                uint argumentIndex = message.Path[ARGUMENT_INDEX];

                if (argumentIndex >= parameterTypes.Length)
                {
                    NetBananaConsole.Warning($"RPC {call.RPCID} on root {call.RootID} has no argument {argumentIndex}");
                    return false;
                }

                if (!IsValueOfType(message.Value, parameterTypes[argumentIndex]))
                {
                    NetBananaConsole.Warning($"RPC {call.RPCID} on root {call.RootID} argument {argumentIndex} is not a {parameterTypes[argumentIndex].Name}");
                    return false;
                }

                arguments[argumentIndex] = message.Value;
            }

            return true;
        }

        private static bool IsValueOfType(object value, Type parameterType)
        {
            if (value == null)
                return parameterType == typeof(string);

            return value.GetType() == parameterType;
        }

        public sealed class PendingCall
        {
            private readonly int authorClientID;
            private readonly uint rootID;
            private readonly uint rpcID;
            private readonly uint callID;
            private readonly float firstReceivedTime;
            private readonly bool isImportant;
            private readonly List<ReplicationMessage> argumentMessages;
            private ReplicationMessage markerMessage;
            private int expectedCount;

            public int AuthorClientID => authorClientID;
            public uint RootID => rootID;
            public uint RPCID => rpcID;
            public uint CallID => callID;
            public float FirstReceivedTime => firstReceivedTime;
            public bool IsImportant => isImportant;
            public IReadOnlyList<ReplicationMessage> ArgumentMessages => argumentMessages;
            public ReplicationMessage MarkerMessage => markerMessage;
            public bool IsComplete => expectedCount != NOT_RECEIVED && argumentMessages.Count >= expectedCount;

            public PendingCall(int authorClientID, uint rootID, uint rpcID, uint callID, float firstReceivedTime, bool isImportant)
            {
                this.authorClientID = authorClientID;
                this.rootID = rootID;
                this.rpcID = rpcID;
                this.callID = callID;
                this.firstReceivedTime = firstReceivedTime;
                this.isImportant = isImportant;
                argumentMessages = new List<ReplicationMessage>();
                expectedCount = NOT_RECEIVED;
            }

            public void SetMarker(ReplicationMessage marker)
            {
                markerMessage = marker;
                expectedCount = (int)marker.Value;
            }

            public void AddArgumentMessage(ReplicationMessage message)
            {
                uint argumentIndex = message.Path[ARGUMENT_INDEX];

                for (int i = 0; i < argumentMessages.Count; i++)
                {
                    if (argumentMessages[i].Path[ARGUMENT_INDEX] == argumentIndex)
                        return;
                }

                argumentMessages.Add(message);
            }
        }
    }
}
