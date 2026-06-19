using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateInt : NetReplicate
    {
        private int newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateInt;
        }

        public NetReplicateInt(List<int> path, int newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateInt()
        {
            newValue = default;
        }
        public override byte[] Serialize()
        {
            List<byte> output = new List<byte>();
            output.AddRange(base.Serialize());
            output.AddRange(BitConverter.GetBytes(newValue));
            return output.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            base.LoadData(message);
            
            newValue = BitConverter.ToInt32(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(int);
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (int)newValue;
        }

        public override PacketType GetPacketType()
        {
            return PacketType.ReplicateInt;
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"Replicate int with path {string.Join(",", path)} and new value {newValue}");
        }

    }
}