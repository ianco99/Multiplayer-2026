using NetBanana.Logs;
using NetBanana.Packets;
using System;

namespace NetBanana.Messages
{
    public class NetDisconnectTimeout : BaseMessage
    {
        public int disconnectedClientId;

        public NetDisconnectTimeout(int disconnectedClientId) : base(PacketType.DisconnectTimeout)
        {
            this.disconnectedClientId = disconnectedClientId;
        }

        public NetDisconnectTimeout() : base(PacketType.DisconnectTimeout)
        {
            disconnectedClientId = default;
        }

        public override byte[] Serialize()
        {
            return BitConverter.GetBytes(disconnectedClientId);
        }

        public override void LoadData(byte[] message)
        {
            disconnectedClientId = BitConverter.ToInt32(message, 0);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"Net disconnect timeout: client {disconnectedClientId}");
        }
    }
}
