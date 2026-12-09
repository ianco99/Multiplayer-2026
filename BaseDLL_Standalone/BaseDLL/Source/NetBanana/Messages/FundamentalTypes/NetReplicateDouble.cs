using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateDouble : NetReplicate
    {
        private double value;

        public override PacketType PacketType => PacketType.ReplicateDouble;
        public override Type ValueType => typeof(double);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (double)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadDouble();
        }
    }
}
