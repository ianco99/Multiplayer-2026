using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateLong : NetReplicate
    {
        private long newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateLong;
        }

        public NetReplicateLong(List<int> path, long newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateLong()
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

            newValue = BitConverter.ToInt64(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (long)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(long);
        }
    }
}