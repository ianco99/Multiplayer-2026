using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateSByte : NetReplicate
    {
        private sbyte newValue;

        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateSByte;
        }

        public NetReplicateSByte(List<int> path, sbyte newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateSByte()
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

            //TODO:
            //newValue = (sbyte)(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (sbyte)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(sbyte);
        }
    }
}
