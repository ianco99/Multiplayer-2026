using System;
using UnityEngine;

namespace Network.Messages
{
    public class NetDisconnectNotify : IMessage
    {
        public void LoadData(byte[] message)
        {
            
        }

        public MessageType GetMessageType()
        {
            return MessageType.DisconnectNotify;
        }

        public byte[] Serialize()
        {
            return BitConverter.GetBytes((int)MessageType.DisconnectNotify);
        }

        public void LogData()
        {
            Debug.Log($"Net disconnect notify");
        }
    }
}