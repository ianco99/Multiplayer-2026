using System;
using System.Collections.Generic;
using UnityEngine;

namespace Network.Messages
{
    public class NetPing : IMessage
    {
        public long Ticks;
        public NetPing(long ticks)
        {
            Ticks = ticks;
        }
        
        public NetPing()
        {
            
        }
        
        public void LoadData(byte[] message)
        {
            Ticks = BitConverter.ToInt64(message, 4);
        }

        public MessageType GetMessageType()
        {
            return MessageType.Ping;
        }

        public byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes((int)MessageType.Ping));
            
            outData.AddRange(BitConverter.GetBytes(Ticks));
            
            return outData.ToArray();
        }

        public void LogData()
        {
            Debug.Log($"NET PING: {Ticks}");
        }
    }
}