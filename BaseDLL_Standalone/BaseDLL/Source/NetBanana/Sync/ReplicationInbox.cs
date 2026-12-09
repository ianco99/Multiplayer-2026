using System.Collections.Generic;
using ianco99.ToolBox.Services;

namespace NetBanana.Sync
{
    internal sealed class ReplicationInbox : IService
    {
        public bool IsPersistance => false;

        private readonly Queue<ReplicationMessage> receivedMessages;

        public int Count => receivedMessages.Count;

        public ReplicationInbox()
        {
            receivedMessages = new Queue<ReplicationMessage>();
        }

        public void Enqueue(ReplicationMessage message)
        {
            receivedMessages.Enqueue(message);
        }

        public bool TryDequeue(out ReplicationMessage message)
        {
            if (receivedMessages.Count == 0)
            {
                message = null;
                return false;
            }

            message = receivedMessages.Dequeue();
            return true;
        }

        public void Clear()
        {
            receivedMessages.Clear();
        }
    }
}
