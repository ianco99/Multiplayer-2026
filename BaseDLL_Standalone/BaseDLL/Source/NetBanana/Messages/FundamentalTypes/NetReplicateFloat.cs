using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateFloat : NetReplicate
    {
        private float value;

        public override PacketType PacketType => PacketType.ReplicateFloat;
        public override Type ValueType => typeof(float);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (float)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadSingle();
        }
    }
}
