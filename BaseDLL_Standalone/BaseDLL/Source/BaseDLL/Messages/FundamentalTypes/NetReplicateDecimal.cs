using NetBanana.Packets;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateDecimal : NetReplicate
    {
        private decimal newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateDecimal;
        }
        public NetReplicateDecimal(List<int> path, decimal newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateDecimal()
        {
            newValue = default;
        }

        public override byte[] Serialize()
        {
            List<byte> output = new List<byte>();
            output.AddRange(base.Serialize());
            //output.AddRange(decimal.GetBits(newValue).SelectMany(BitConverter.GetBytes));
            return output.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            base.LoadData(message);

            //TODO:
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (decimal)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(decimal);
        }
    }
}