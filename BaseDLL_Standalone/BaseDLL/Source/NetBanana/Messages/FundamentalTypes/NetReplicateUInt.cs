using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateUInt : NetReplicate
    {
        private uint value;

        public override PacketType PacketType => PacketType.ReplicateUInt;
        public override Type ValueType => typeof(uint);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (uint)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadUInt32();
        }
    }
}
