using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateChar : NetReplicate
    {
        private char newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateChar;
        }

        public NetReplicateChar(List<int> path, char newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateChar()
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

            newValue = BitConverter.ToChar(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (char)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(char);
        }
    }
}