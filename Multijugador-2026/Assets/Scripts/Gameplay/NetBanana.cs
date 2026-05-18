using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class NetBanana : MonoBehaviour, INetworkObject
    {
        public int NetworkId { get; set; }
        public int OwnerClientId { get; set; }
        public int TypeId => 3;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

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
            if (!NetworkService.IsServer) return;

            NetPlayerCar car = other.GetComponentInParent<NetPlayerCar>();
            if (car == null) return;

            BroadcastCarEffect(car.NetworkId, NetCarEffect.EFFECT_SPIN, 3f);
            NetworkFactory.ServerDespawn(NetworkId);
        }

        private void BroadcastCarEffect(int targetCarNetworkId, int effectType, float duration)
        {
            NetCarEffect msg = new NetCarEffect();
            msg.targetCarNetworkId = targetCarNetworkId;
            msg.effectType = effectType;
            msg.duration = duration;
            byte[] payload = msg.Serialize();

            foreach (KeyValuePair<int, Client> kv in NetworkService.Connections)
            {
                if (kv.Value.ipEndPoint == null) continue;
                NetworkPacket packet = NetworkService.CustomPacket(
                    new PacketType(NetCarEffect.ID),
                    PacketMetadata.Critical,
                    kv.Key,
                    payload);
                NetworkService.SendToConnection(packet, kv.Value.ipEndPoint);
            }
        }
    }
}
