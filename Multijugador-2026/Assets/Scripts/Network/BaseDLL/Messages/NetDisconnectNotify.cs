using System;
using Network.Packets;
using UnityEngine;

namespace Network.Messages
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
            return BitConverter.GetBytes((int)PacketType.DisconnectNotify);
        }

        public override void LogData()
        {
            Debug.Log($"Net disconnect notify");
        }
    }
}