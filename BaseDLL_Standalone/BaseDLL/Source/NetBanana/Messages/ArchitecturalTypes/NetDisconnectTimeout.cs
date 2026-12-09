using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    internal sealed class NetDisconnectTimeout : NetMessage
    {
        private int timedOutClientID;

        public override PacketType PacketType => PacketType.DisconnectTimeout;
        public int TimedOutClientID => timedOutClientID;

        public NetDisconnectTimeout()
        {
        }

        public NetDisconnectTimeout(int timedOutClientID)
        {
            this.timedOutClientID = timedOutClientID;
        }

        protected override void Write(BinaryWriter writer)
        {
            writer.Write(timedOutClientID);
        }

        protected override void Read(BinaryReader reader)
        {
            timedOutClientID = reader.ReadInt32();
        }
    }
}
