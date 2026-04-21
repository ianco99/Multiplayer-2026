using System;
using System.Collections.Generic;
using Network.Packets;
using UnityEngine;

namespace Network.Messages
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

            outData.AddRange(BitConverter.GetBytes((int)PacketType.Ping));
            
            outData.AddRange(BitConverter.GetBytes(Ticks));
            
            return outData.ToArray();
        }

        public override void LogData()
        {
            Debug.Log($"NET PING:");
        }
    }
}