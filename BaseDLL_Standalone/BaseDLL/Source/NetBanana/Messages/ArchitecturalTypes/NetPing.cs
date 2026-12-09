using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    internal sealed class NetPing : NetMessage
    {
        private long sentTicks;

        public override PacketType PacketType => PacketType.Ping;
        public long SentTicks => sentTicks;

        public NetPing()
        {
        }

        public NetPing(long sentTicks)
        {
            this.sentTicks = sentTicks;
        }

        protected override void Write(BinaryWriter writer)
        {
            writer.Write(sentTicks);
        }

        protected override void Read(BinaryReader reader)
        {
            sentTicks = reader.ReadInt64();
        }
    }
}
