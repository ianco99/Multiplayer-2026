using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Utils;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace NetBanana.Messages
{
    public class NetSpawnRequest : BaseMessage
    {
        public int TypeId;
        public int OwnerId;
        public Vector3 SpawnPosition;
        public Quaternion SpawnRotation;

        public NetSpawnRequest(int typeId, int ownerId, Vector3 spawnPosition, Quaternion spawnRotation) : base(PacketType.SpawnRequest)
        {
            TypeId = typeId;
            OwnerId = ownerId;
            SpawnPosition = spawnPosition;
            SpawnRotation = spawnRotation;
        }

        public NetSpawnRequest() : base(PacketType.SpawnRequest)
        {
            TypeId = 0;
            OwnerId = default(int);
            SpawnPosition = default(Vector3);
            SpawnRotation = default(Quaternion);
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(TypeId));
            outData.AddRange(BitConverterExtensions.GetBytes(SpawnPosition));
            outData.AddRange(BitConverterExtensions.GetBytes(SpawnRotation));
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            TypeId = BitConverter.ToInt32(message, 0);
            SpawnPosition = BitConverterExtensions.ToVector3(message, sizeof(int));
            SpawnRotation = BitConverterExtensions.ToQuaternion(message, sizeof(int) + BitConverterExtensions.SIZE_OF_VECTOR3);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetSpawnRequest typeId={TypeId} position={SpawnPosition} rotation={SpawnRotation}");
        }
    }
}
