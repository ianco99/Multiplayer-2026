using NetBanana.Logs;
using NetBanana.Packets;
using System;

namespace NetBanana.Messages
{
    public class NetMatchWinner : BaseMessage
    {
        public int winnerClientId;

        public NetMatchWinner(int winnerClientId) : base(PacketType.MatchWinner)
        {
            this.winnerClientId = winnerClientId;
        }

        public NetMatchWinner() : base(PacketType.MatchWinner)
        {
            winnerClientId = default;
        }

        public override byte[] Serialize()
        {
            return BitConverter.GetBytes(winnerClientId);
        }

        public override void LoadData(byte[] message)
        {
            winnerClientId = BitConverter.ToInt32(message, 0);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"Net match winner: client {winnerClientId}");
        }
    }
}
