using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateString : NetReplicate
    {
        private string value;

        public override PacketType PacketType => PacketType.ReplicateString;
        public override Type ValueType => typeof(string);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (string)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            WriteNullableString(writer, value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = ReadNullableString(reader);
        }
    }
}
