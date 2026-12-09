using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateShort : NetReplicate
    {
        private short value;

        public override PacketType PacketType => PacketType.ReplicateShort;
        public override Type ValueType => typeof(short);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (short)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadInt16();
        }
    }
}
