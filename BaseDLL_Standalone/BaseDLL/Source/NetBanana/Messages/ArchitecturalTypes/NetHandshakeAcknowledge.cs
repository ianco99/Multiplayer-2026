using System.IO;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    internal sealed class NetHandshakeAcknowledge : NetMessage
    {
        private bool isAccepted;
        private int rejectReason;
        private int clientID;
        private int role;
        private long connectionSeed;
        private string text;

        public override PacketType PacketType => PacketType.HandshakeServer;
        public bool IsAccepted => isAccepted;
        public int RejectReason => rejectReason;
        public int ClientID => clientID;
        public int Role => role;
        public long ConnectionSeed => connectionSeed;
        public string Text => text;

        public NetHandshakeAcknowledge()
        {
            text = string.Empty;
        }

        public NetHandshakeAcknowledge(bool isAccepted, int rejectReason, int clientID, int role, long connectionSeed, string text)
        {
            this.isAccepted = isAccepted;
            this.rejectReason = rejectReason;
            this.clientID = clientID;
            this.role = role;
            this.connectionSeed = connectionSeed;
            this.text = text;
        }

        protected override void Write(BinaryWriter writer)
        {
            writer.Write(isAccepted);
            writer.Write(rejectReason);
            writer.Write(clientID);
            writer.Write(role);
            writer.Write(connectionSeed);
            WriteNullableString(writer, text);
        }

        protected override void Read(BinaryReader reader)
        {
            isAccepted = reader.ReadBoolean();
            rejectReason = reader.ReadInt32();
            clientID = reader.ReadInt32();
            role = reader.ReadInt32();
            connectionSeed = reader.ReadInt64();
            text = ReadNullableString(reader);
        }
    }
}
