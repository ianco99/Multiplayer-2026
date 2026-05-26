using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetPong : BaseMessage
    {
        private long _ticks;
        public NetPong(long ticks) : base(PacketType.Pong)
        {
            _ticks = ticks;
        }
        
        public NetPong() : base(PacketType.Pong)
        {
            
        }
        
        public override void LoadData(byte[] message)
        {
            _ticks = BitConverter.ToInt64(message, 4);
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes(PacketType.Pong.Value));
            
            outData.AddRange(BitConverter.GetBytes(_ticks));
            
            return outData.ToArray();
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NET PONG: {_ticks}");
        }
    }
}