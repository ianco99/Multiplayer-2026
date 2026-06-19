using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    internal class NetReplicate : IMessage
    {
        protected List<int> path;

        public NetReplicate(List<int> path)
        {
            this.path = path;
        }

        public NetReplicate()
        {
            path = new List<int>();
        }

        public virtual PacketType GetPacketType()
        {
            return PacketType.ReplicateField;
        }

        public virtual PacketType GetReplicationType() { return default; }

        public List<int> Path => path;
        public virtual object GetReplicateValue() { return default; }
        public virtual object GetReplicateType() { return default; }

        public void SetReplicateData(List<int> path, object newValue)
        {
            this.path = new List<int>(path);
            SetReplicateValue(newValue);
        }

        protected virtual void SetReplicateValue(object newValue) { }

        public virtual void LoadData(byte[] message)
        {
            path.Clear();

            int pathCount = 0;

            pathCount = BitConverter.ToInt32(message, 0);

            for (int i = 0; i < pathCount; i++)
            {
                path.Add(BitConverter.ToInt32(message, 4 + (i * 4)));
            }
        }

        public virtual void LogData()
        {
            NetBananaConsole.Error("THIS IS A TODO");
        }

        public virtual byte[] Serialize()
        {
            List<byte> bytes = new List<byte>();

            bytes.AddRange(BitConverter.GetBytes(path.Count));

            for (int i = 0; i < path.Count; i++)
            {
                bytes.AddRange(BitConverter.GetBytes(path[i]));
            }

            return bytes.ToArray();
        }
    }
}
