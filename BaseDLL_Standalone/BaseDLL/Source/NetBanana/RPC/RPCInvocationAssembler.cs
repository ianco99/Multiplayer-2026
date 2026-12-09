using System;
using System.Collections.Generic;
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
        public const int FIRST_ARGUMENT_SEGMENT = 5;
        public const int MARKER_PATH_LENGTH = 4;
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

            if (path.Length < MARKER_PATH_LENGTH)
                return false;

            (int authorClientID, uint rootID, uint rpcID, uint callID) key = (message.AuthorClientID, path[ROOT_INDEX], path[RPC_ID_INDEX], path[CALL_ID_INDEX]);

            if (!callByKey.TryGetValue(key, out PendingCall call))
            {
                bool isImportant = NetworkPacket.ResolveTier(message.Metadata) != DeliveryTier.Simple && NetworkPacket.ResolveTier(message.Metadata) != DeliveryTier.Sortable;
                call = new PendingCall(key.authorClientID, key.rootID, key.rpcID, key.callID, now, isImportant);
                callByKey.Add(key, call);
            }

            if (path.Length == MARKER_PATH_LENGTH)
                call.SetExpectedCount((int)message.Value);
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

        public object[] BuildArguments(PendingCall call, Type[] parameterTypes, ReplicationBinder replicationBinder)
        {
            object[] arguments = new object[parameterTypes.Length];
            List<ReplicationMessage> messages = new List<ReplicationMessage>(call.ArgumentMessages);
            messages.Sort(CompareApplyOrder);

            for (int i = 0; i < messages.Count; i++)
            {
                uint argumentIndex = messages[i].Path[ARGUMENT_INDEX];

                if (argumentIndex >= parameterTypes.Length)
                    continue;

                arguments[argumentIndex] = replicationBinder.ApplyToValue(arguments[argumentIndex], parameterTypes[argumentIndex],
                    messages[i].Path, FIRST_ARGUMENT_SEGMENT, messages[i].Value);
            }

            replicationBinder.ForgetPrefix($"{call.RootID}.{SyncPath.RPC_SEGMENT}.{call.RPCID}.{call.CallID}.");
            return arguments;
        }

        private static int CompareApplyOrder(ReplicationMessage first, ReplicationMessage second)
        {
            if (first.IsStructural != second.IsStructural)
                return first.IsStructural ? -1 : 1;

            return first.Path.Length.CompareTo(second.Path.Length);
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
            private int expectedCount;

            public int AuthorClientID => authorClientID;
            public uint RootID => rootID;
            public uint RPCID => rpcID;
            public uint CallID => callID;
            public float FirstReceivedTime => firstReceivedTime;
            public bool IsImportant => isImportant;
            public IReadOnlyList<ReplicationMessage> ArgumentMessages => argumentMessages;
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

            public void SetExpectedCount(int count)
            {
                expectedCount = count;
            }

            public void AddArgumentMessage(ReplicationMessage message)
            {
                argumentMessages.Add(message);
            }
        }
    }
}
