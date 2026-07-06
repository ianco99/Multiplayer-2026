using System.Collections.Generic;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using UnityEngine;

namespace Testing
{
    public class TestSpawnCoordinator : MonoBehaviour
    {
        public const int TestEntityTypeId = 900;

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public List<TestNetEntity> Spawned { get; } = new List<TestNetEntity>();

        void Start()
        {
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnRequest>>(OnSpawnRequestServer);
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApprovedClient);
        }

        void OnDestroy()
        {
            if (!ServiceProvider.Instance.ContainsService<EventBus>())
                return;

            EventBus.UnSubscribe<ProcessPacketEvent<NetSpawnRequest>>(OnSpawnRequestServer);
            EventBus.UnSubscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApprovedClient);
        }

        public void RequestSpawn()
        {
            NetworkService.SpawnRequestPacket(TestEntityTypeId, System.Numerics.Vector3.Zero, System.Numerics.Quaternion.Identity);
        }

        void OnSpawnRequestServer(in ProcessPacketEvent<NetSpawnRequest> callback)
        {
            if (callback.message.TypeId != TestEntityTypeId)
                return;

            if (!NetworkService.IsServer)
                return;

            int owner = callback.packet.clientId;
            uint localId = (uint)(Spawned.Count + 1);
            SpawnLocal(owner, localId, false, callback.message.SpawnPosition, callback.message.SpawnRotation);
        }

        void OnSpawnApprovedClient(in ProcessPacketEvent<NetSpawnApproval> callback)
        {
            if (callback.message.TypeId != TestEntityTypeId)
                return;

            if (NetworkService.IsServer)
                return;

            SpawnLocal(callback.message.OwnerClientId, callback.message.EntityInstanceId, true, callback.message.Position, callback.message.Rotation);
        }

        void SpawnLocal(int ownerClientId, uint netId, bool hasNetId, System.Numerics.Vector3 position, System.Numerics.Quaternion rotation)
        {
            Vector3 unityPosition = new Vector3(position.X, position.Y, position.Z);
            Quaternion unityRotation = new Quaternion(rotation.X, rotation.Y, rotation.Z, rotation.W);

            NetworkSpawnContext.SetPendingOwner(ownerClientId);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"TestEntity_{Spawned.Count}";
            go.transform.SetPositionAndRotation(unityPosition, unityRotation);

            TestNetEntity entity = go.AddComponent<TestNetEntity>();
            entity.netId = netId;
            entity.hasNetId = hasNetId;

            Spawned.Add(entity);
        }
    }
}
