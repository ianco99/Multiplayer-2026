using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateFloat : NetReplicate
    {
        private float newValue;

        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateFloat;
        }

        public NetReplicateFloat(List<int> path, float newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateFloat()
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

            newValue = BitConverter.ToSingle(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (float)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(float);
        }
    }
}