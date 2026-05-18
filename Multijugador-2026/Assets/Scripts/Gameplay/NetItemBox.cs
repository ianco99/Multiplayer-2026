using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class NetItemBox : MonoBehaviour, INetworkObject
    {
        public int NetworkId { get; set; }
        public int OwnerClientId { get; set; }
        public int TypeId => 2;
        public bool IsActive { get; set; } = true;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public byte[] SerializeInitialState()
        {
            List<byte> data = new List<byte>();
            Vector3 pos = transform.position;
            data.AddRange(BitConverter.GetBytes(pos.x));
            data.AddRange(BitConverter.GetBytes(pos.y));
            data.AddRange(BitConverter.GetBytes(pos.z));
            return data.ToArray();
        }

        public void LoadInitialState(byte[] state)
        {
            if (state == null || state.Length < 12) return;
            float x = BitConverter.ToSingle(state, 0);
            float y = BitConverter.ToSingle(state, 4);
            float z = BitConverter.ToSingle(state, 8);
            transform.position = new Vector3(x, y, z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (NetworkService.IsServer) return;
            if (!IsActive) return;

            NetPlayerCar car = other.GetComponentInParent<NetPlayerCar>();
            if (car == null) return;
            if (car.OwnerClientId != NetworkService.MyClientId) return;

            IsActive = false;

            NetItemBoxClaim msg = new NetItemBoxClaim();
            msg.boxNetworkId = NetworkId;
            NetworkPacket packet = NetworkService.CustomPacket(
                new PacketType(NetItemBoxClaim.ID),
                PacketMetadata.Critical,
                NetworkService.MyClientId,
                msg.Serialize());
            NetworkService.SendToServer(packet);
        }
    }
}
