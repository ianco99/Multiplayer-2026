using NetBanana.Logs;
using NetBanana.Packets;
using NetBanana.Utils;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace NetBanana.Messages
{
    public class NetSpawnApproval : BaseMessage
    {
        public int TypeId;
        public int OwnerClientId;
        public uint EntityInstanceId;
        public Vector3 Position;
        public Quaternion Rotation;

        public NetSpawnApproval(int typeId, int ownerClientId, uint entityInstanceId, Vector3 position, Quaternion rotation)
            : base(PacketType.SpawnApproval)
        {
            TypeId = typeId;
            OwnerClientId = ownerClientId;
            EntityInstanceId = entityInstanceId;
            Position = position;
            Rotation = rotation;
        }

        public NetSpawnApproval() : base(PacketType.SpawnApproval)
        {
            EntityInstanceId = 0;
            TypeId = 0;
            OwnerClientId = 0;
            Position = default(Vector3);
            Rotation = default(Quaternion);
        }

        public override byte[] Serialize()
        {
            List<byte> outData = new List<byte>();
            outData.AddRange(BitConverter.GetBytes(EntityInstanceId));
            outData.AddRange(BitConverter.GetBytes(TypeId));
            outData.AddRange(BitConverter.GetBytes(OwnerClientId));
            outData.AddRange(BitConverterExtensions.GetBytes(Position));
            outData.AddRange(BitConverterExtensions.GetBytes(Rotation));
            return outData.ToArray();
        }

        public override void LoadData(byte[] message)
        {
            EntityInstanceId = BitConverter.ToUInt32(message, 0);
            TypeId = BitConverter.ToInt32(message, sizeof(uint));
            OwnerClientId = BitConverter.ToInt32(message, sizeof(uint) + sizeof(int));
            Position = BitConverterExtensions.ToVector3(message, sizeof(uint) + sizeof(int) + sizeof(int));
            Rotation = BitConverterExtensions.ToQuaternion(message, sizeof(uint) + sizeof(int) + sizeof(int) + BitConverterExtensions.SIZE_OF_QUATERNION);
        }

        public override void LogData()
        {
            NetBananaConsole.Log($"NetSpawnApproval networkId={EntityInstanceId} typeId={TypeId} owner={OwnerClientId}");
        }
    }
}
