using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    internal sealed class NetDisconnectNotify : NetMessage
    {
        private int reason;
        private string text;

        public override PacketType PacketType => PacketType.DisconnectNotify;
        public int Reason => reason;
        public string Text => text;

        public NetDisconnectNotify()
        {
            text = string.Empty;
        }

        public NetDisconnectNotify(int reason, string text)
        {
            this.reason = reason;
            this.text = text;
        }

        protected override void Write(BinaryWriter writer)
        {
            writer.Write(reason);
            WriteNullableString(writer, text);
        }

        protected override void Read(BinaryReader reader)
        {
            reason = reader.ReadInt32();
            text = ReadNullableString(reader);
        }
    }
}
