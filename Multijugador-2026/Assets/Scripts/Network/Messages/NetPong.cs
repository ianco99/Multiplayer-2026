using System;
using System.Collections.Generic;
using UnityEngine;

namespace Network.Messages
{
    public class NetPong : IMessage
    {
        private long _ticks;
        public NetPong(long ticks)
        {
            _ticks = ticks;
        }
        
        public NetPong()
        {
            
        }
        
        public void LoadData(byte[] message)
        {
            _ticks = BitConverter.ToInt64(message, 4);
        }

        public MessageType GetMessageType()
        {
            return MessageType.Pong;
        }

        public byte[] Serialize()
        {
            List<byte> outData = new List<byte>();

            outData.AddRange(BitConverter.GetBytes((int)MessageType.Pong));
            
            outData.AddRange(BitConverter.GetBytes(_ticks));
            
            return outData.ToArray();
        }

        public void LogData()
        {
            Debug.Log($"NET PONG: {_ticks}");
        }
    }
}