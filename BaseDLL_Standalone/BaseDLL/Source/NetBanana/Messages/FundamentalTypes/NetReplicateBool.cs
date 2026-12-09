using System;
using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.FundamentalTypes
{
    internal sealed class NetReplicateBool : NetReplicate
    {
        private bool value;

        public override PacketType PacketType => PacketType.ReplicateBool;
        public override Type ValueType => typeof(bool);
        public override object Value => value;

        protected override void SetValue(object value)
        {
            this.value = (bool)value;
        }

        protected override void WriteValue(BinaryWriter writer)
        {
            writer.Write(value);
        }

        protected override void ReadValue(BinaryReader reader)
        {
            value = reader.ReadBoolean();
        }
    }
}
