using ianco99.ToolBox.Services;
using Network;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gameplay
{
    public class NetBullet : MonoBehaviour, INetworkObject
    {
        public int NetworkId { get; set; }
        public int OwnerClientId { get; set; }
        public int TypeId => 5;

        private const float BULLET_SPEED = 20f;
        private const float LIFETIME = 10f;

        private float _elapsed;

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

        private void FixedUpdate()
        {
            if (!NetworkService.IsServer) return;

            _elapsed += Time.fixedDeltaTime;
            if (_elapsed >= LIFETIME)
            {
                NetworkFactory.ServerDespawn(NetworkId);
                return;
            }

            NetPlayerCar target = FindTargetCar();
            if (target == null) return;

            Vector3 dir = (target.transform.position - transform.position).normalized;
            transform.position += dir * BULLET_SPEED * Time.fixedDeltaTime;
        }

        private NetPlayerCar FindTargetCar()
        {
            NetPlayerCar[] allCars = FindObjectsOfType<NetPlayerCar>();
            for (int i = 0; i < allCars.Length; i++)
            {
                if (allCars[i].OwnerClientId != OwnerClientId)
                    return allCars[i];
            }
            return null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!NetworkService.IsServer) return;

            NetPlayerCar car = other.GetComponentInParent<NetPlayerCar>();
            if (car == null) return;
            if (car.OwnerClientId == OwnerClientId) return;

            BroadcastCarEffect(car.NetworkId, NetCarEffect.EFFECT_STOPPED, 5f);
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
