using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateUShort : NetReplicate
    {
        private ushort newValue;

        public override PacketType GetReplicationType()
        {
            return PacketType.ReplicateUShort;
        }

        public NetReplicateUShort(List<int> path, ushort newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateUShort()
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

        override public void LoadData(byte[] message)
        {
            base.LoadData(message);
            newValue = BitConverter.ToUInt16(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (ushort)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(ushort);
        }
    }
}