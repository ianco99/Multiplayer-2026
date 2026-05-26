using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetDespawn : BaseMessage
    {
        public int NetworkId;

        public NetDespawn(int networkId) : base(PacketType.Despawn)
        {
            NetworkId = networkId;
        }

        public NetDespawn() : base(PacketType.Despawn)
        {
            NetworkId = 0;
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(PacketType.Despawn.Value));
            outData.AddRange(BitConverter.GetBytes(NetworkId));
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            NetworkId = BitConverter.ToInt32(message, 4);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetDespawn networkId={NetworkId}");
        }
    }
}
