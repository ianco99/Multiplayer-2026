using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetPing : BaseMessage
    {
        public long Ticks;
        public NetPing(long ticks) : base(PacketType.Ping)
        {
            Ticks = ticks;
        }
        
        public NetPing() : base(PacketType.Ping)
        {
            
        }
        
        public override void LoadData(byte[] message)
        {
            
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(PacketType.Ping.Value));
            
            outData.AddRange(BitConverter.GetBytes(Ticks));
            
            return outData.ToArray();
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NET PING:");
        }
    }
}