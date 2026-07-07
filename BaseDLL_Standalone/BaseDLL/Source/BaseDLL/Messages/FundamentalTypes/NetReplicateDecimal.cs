using NetBanana.Packets;
using System;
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
            int[] bits = decimal.GetBits(newValue);
            for (int i = 0; i < bits.Length; i++)
            {
                output.AddRange(BitConverter.GetBytes(bits[i]));
            }
            return output.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            base.LoadData(message);

            int offset = 4 + 4 * path.Count;
            int[] bits = new int[4];
            for (int i = 0; i < bits.Length; i++)
            {
                bits[i] = BitConverter.ToInt32(message, offset + i * 4);
            }
            newValue = new decimal(bits);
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