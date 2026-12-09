using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateUShort : NetReplicate
    {
        private ushort value;

        public override PacketType PacketType => PacketType.ReplicateUShort;
        public override Type ValueType => typeof(ushort);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (ushort)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadUInt16();
        }
    }
}
