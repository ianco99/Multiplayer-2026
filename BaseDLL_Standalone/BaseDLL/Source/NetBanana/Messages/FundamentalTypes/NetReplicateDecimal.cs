using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateDecimal : NetReplicate
    {
        private decimal value;

        public override PacketType PacketType => PacketType.ReplicateDecimal;
        public override Type ValueType => typeof(decimal);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (decimal)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadDecimal();
        }
    }
}
