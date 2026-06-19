using NetBanana.Packets;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateByte : NetReplicate
    {
        private byte newValue;
        public override PacketType GetReplicationType()
        {
            return PacketType.ReplicateByte;
        }

        public NetReplicateByte(List<int> path, byte newValue) : base(path)
        {
            this.newValue = newValue;
        }

        public NetReplicateByte()
        {
            this.newValue = default;
        }

        public override byte[] Serialize()
        {
            List<byte> output = new List<byte>();
            output.AddRange(base.Serialize());
            output.Add(newValue);
            return output.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            base.LoadData(message);

            newValue = message[4 + 4 * path.Count];
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (byte)newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(byte);
        }
    }
}