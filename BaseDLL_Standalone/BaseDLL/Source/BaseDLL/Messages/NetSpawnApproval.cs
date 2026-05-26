using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;

namespace NetBanana.Messages
{
    public class NetSpawnApproval : BaseMessage
    {
        public int NetworkId;
        public int TypeId;
        public int OwnerClientId;
        public byte[] InitialState;

        public NetSpawnApproval(int networkId, int typeId, int ownerClientId, byte[] initialState)
            : base(PacketType.SpawnApproval)
        {
            NetworkId = networkId;
            TypeId = typeId;
            OwnerClientId = ownerClientId;
            InitialState = initialState;
        }

        public NetSpawnApproval() : base(PacketType.SpawnApproval)
        {
            NetworkId = 0;
            TypeId = 0;
            OwnerClientId = 0;
            InitialState = Array.Empty<byte>();
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(PacketType.SpawnApproval.Value));
            outData.AddRange(BitConverter.GetBytes(NetworkId));
            outData.AddRange(BitConverter.GetBytes(TypeId));
            outData.AddRange(BitConverter.GetBytes(OwnerClientId));
            outData.AddRange(BitConverter.GetBytes(InitialState.Length));
            outData.AddRange(InitialState);
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            NetworkId = BitConverter.ToInt32(message, 4);
            TypeId = BitConverter.ToInt32(message, 8);
            OwnerClientId = BitConverter.ToInt32(message, 12);
            int stateLen = BitConverter.ToInt32(message, 16);
            InitialState = new byte[stateLen];
            for (int i = 0; i < stateLen; i++)
            {
                InitialState[i] = message[20 + i];
            }
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetSpawnApproval networkId={NetworkId} typeId={TypeId} owner={OwnerClientId}");
        }
    }
}
