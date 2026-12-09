using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateSByte : NetReplicate
    {
        private sbyte value;

        public override PacketType PacketType => PacketType.ReplicateSByte;
        public override Type ValueType => typeof(sbyte);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (sbyte)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadSByte();
        }
    }
}
