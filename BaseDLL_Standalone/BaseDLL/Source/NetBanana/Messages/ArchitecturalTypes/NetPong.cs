using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    internal sealed class NetPong : NetMessage
    {
        private long echoedTicks;

        public override PacketType PacketType => PacketType.Pong;
        public long EchoedTicks => echoedTicks;

        public NetPong()
        {
        }

        public NetPong(long echoedTicks)
        {
            this.echoedTicks = echoedTicks;
        }

        protected override void Write(BinaryWriter writer)
        {
            writer.Write(echoedTicks);
        }

        protected override void Read(BinaryReader reader)
        {
            echoedTicks = reader.ReadInt64();
        }
    }
}
