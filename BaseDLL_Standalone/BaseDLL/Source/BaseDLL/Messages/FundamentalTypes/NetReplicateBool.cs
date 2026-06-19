using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages.FundamentalTypes
{
    internal class NetReplicateBool : NetReplicate
    {
        private bool newValue;
        public override PacketType GetReplicationType()
        {
            //useful in message handler
            return PacketType.ReplicateBool;
        }

        public NetReplicateBool()
        {
            newValue = default;
        }

        public NetReplicateBool(List<int> path, bool newValue) : base(path)
        {
            this.newValue = newValue;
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

            newValue = BitConverter.ToBoolean(message, 4 + 4 * path.Count);
        }

        public override object GetReplicateValue()
        {
            return newValue;
        }

        public override object GetReplicateType()
        {
            return typeof(bool);
        }

        protected override void SetReplicateValue(object newValue)
        {
            this.newValue = (bool)newValue;
        }
    }
}