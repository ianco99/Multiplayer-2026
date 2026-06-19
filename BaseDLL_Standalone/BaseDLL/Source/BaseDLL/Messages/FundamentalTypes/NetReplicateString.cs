using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateString : NetReplicate
    {
        private string newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateString;
        }
        public NetReplicateString(List<int> path, string newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateString()
        {
            newValue = default;
        }

        public override byte[] Serialize()
        {
            List<byte> output = new List<byte>();
            output.AddRange(base.Serialize());
            output.AddRange(BitConverter.GetBytes(newValue.Length));
            output.AddRange(System.Text.Encoding.UTF8.GetBytes(newValue));
            return output.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            base.LoadData(message);

            newValue = System.Text.Encoding.UTF8.GetString(message, 4 + 4 * path.Count + 4, BitConverter.ToInt32(message, 4 + 4 * path.Count));
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(string);
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (string)newValue;
        }
    }
}