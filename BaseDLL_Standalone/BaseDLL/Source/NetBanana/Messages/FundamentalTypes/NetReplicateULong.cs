using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateULong : NetReplicate
    {
        private ulong value;

        public override PacketType PacketType => PacketType.ReplicateULong;
        public override Type ValueType => typeof(ulong);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (ulong)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadUInt64();
        }
    }
}
