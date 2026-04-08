using System;
using Network.Packets;
using UnityEngine;

namespace Network.Messages
{
    public class NetDisconnectNotify : IMessage
    {
        public void LoadData(byte[] message)
        {
            
        }

        public PacketType GetMessageType()
        {
            return PacketType.DisconnectNotify;
        }

        public byte[] Serialize()
        {
            return BitConverter.GetBytes((int)PacketType.DisconnectNotify);
        }

        public void LogData()
        {
            Debug.Log($"Net disconnect notify");
        }
    }
}