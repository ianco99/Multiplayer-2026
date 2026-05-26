using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetSpawnRequest : BaseMessage
    {
        public int TypeId;
        public byte[] InitialState;

        public NetSpawnRequest(int typeId, byte[] initialState) : base(PacketType.SpawnRequest)
        {
            TypeId = typeId;
            InitialState = initialState;
        }

        public NetSpawnRequest() : base(PacketType.SpawnRequest)
        {
            TypeId = 0;
            InitialState = Array.Empty<byte>();
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(PacketType.SpawnRequest.Value));
            outData.AddRange(BitConverter.GetBytes(TypeId));
            outData.AddRange(BitConverter.GetBytes(InitialState.Length));
            outData.AddRange(InitialState);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            TypeId = BitConverter.ToInt32(message, 4);
            int stateLen = BitConverter.ToInt32(message, 8);
            InitialState = new byte[stateLen];
            for (int i = 0; i < stateLen; i++)
            {
                InitialState[i] = message[12 + i];
            }
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetSpawnRequest typeId={TypeId} stateLen={InitialState.Length}");
        }
    }
}
