using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateULong : NetReplicate
    {
        private ulong newValue;

        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateULong;
        }

        public NetReplicateULong(List<int> path, ulong value) : base(path)
        {
            newValue = value;
        }

        public NetReplicateULong()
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

            newValue = BitConverter.ToUInt64(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (ulong)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(ulong);
        }
    }
}