using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateChar : NetReplicate
    {
        private char value;

        public override PacketType PacketType => PacketType.ReplicateChar;
        public override Type ValueType => typeof(char);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (char)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write((ushort)value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = (char)reader.ReadUInt16();
        }
    }
}
