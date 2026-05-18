using Network;
using System;

namespace Gameplay
{
    public class CarNetworkData : INetworkObject
    {
        public int NetworkId { get; set; }
        public int OwnerClientId { get; set; }
        public int TypeId => 1;

        public float PosX;
        public float PosY;
        public float PosZ;
        public float Yaw;

        public CarNetworkData(int networkId, int ownerClientId)
        {
            NetworkId = networkId;
            OwnerClientId = ownerClientId;
        }

        public byte[] SerializeInitialState() => Array.Empty<byte>();
        public void LoadInitialState(byte[] data) { }
    }
}
