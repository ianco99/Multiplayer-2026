using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateLong : NetReplicate
    {
        private long value;

        public override PacketType PacketType => PacketType.ReplicateLong;
        public override Type ValueType => typeof(long);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (long)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadInt64();
        }
    }
}
