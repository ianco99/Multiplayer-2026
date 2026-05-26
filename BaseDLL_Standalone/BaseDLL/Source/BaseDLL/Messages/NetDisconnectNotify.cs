using NetBanana.Logs;
using NetBanana.Packets;
using System;

namespace NetBanana.Messages
{
    public class NetDisconnectNotify : BaseMessage
    {
        public NetDisconnectNotify() : base(PacketType.DisconnectNotify)
        {

        }

        public override void LoadData(byte[] message)
        {
            
        }

        public override byte[] Serialize()
        {
            return BitConverter.GetBytes(PacketType.DisconnectNotify.Value);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"Net disconnect notify");
        }
    }
}