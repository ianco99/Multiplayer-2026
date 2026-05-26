using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetDespawnRequest : BaseMessage
    {
        public int NetworkId;

        public NetDespawnRequest(int networkId) : base(PacketType.DespawnRequest)
        {
            NetworkId = networkId;
        }

        public NetDespawnRequest() : base(PacketType.DespawnRequest)
        {
            NetworkId = 0;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(PacketType.DespawnRequest.Value));
            outData.AddRange(BitConverter.GetBytes(NetworkId));
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            NetworkId = BitConverter.ToInt32(message, 4);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetDespawnRequest networkId={NetworkId}");
        }
    }
}
