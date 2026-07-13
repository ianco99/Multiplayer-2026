using NetBanana.Logs;
using NetBanana.Packets;

namespace NetBanana.Messages.ArchitecturalTypes
{
    public class NetGameStart : BaseMessage
    {
        public NetGameStart() : base(PacketType.GameStart)
        {
        }

        public override void LoadData(byte[] message)
        {

        }

        public override void LogData()
        {
            NetBananaConsole.Log("Net game start message");
        }

        public override byte[] Serialize()
        {
            return new byte[]{ };
        }
    }
}
