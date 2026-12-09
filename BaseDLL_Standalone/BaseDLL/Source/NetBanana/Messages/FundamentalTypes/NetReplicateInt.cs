using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateInt : NetReplicate
    {
        private int value;

        public override PacketType PacketType => PacketType.ReplicateInt;
        public override Type ValueType => typeof(int);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (int)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadInt32();
        }
    }
}
