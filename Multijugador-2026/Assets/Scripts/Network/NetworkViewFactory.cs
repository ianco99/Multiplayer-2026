using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Messages;
using UnityEngine;

namespace Gameplay
{
    public sealed class NetworkViewFactory : MonoBehaviour
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        [SerializeField] private NetworkPrefabRegistry prefabRegistry;

        private void Awake()
        {
            EventBus.Subscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApproved);
        }

        private void OnDestroy()
        {
            EventBus.UnSubscribe<ProcessPacketEvent<NetSpawnApproval>>(OnSpawnApproved);
        }

        private void OnSpawnApproved(in ProcessPacketEvent<NetSpawnApproval> callback)
        {
            if (!prefabRegistry.TryGetPrefab(callback.message.TypeId, out GameObject prefab))
            {
                Debug.LogError($"NetworkViewFactory: no prefab registered for typeId={callback.message.TypeId}");
                return;
            }

            Vector3 position = new Vector3(callback.message.Position.X, callback.message.Position.Y, callback.message.Position.Z);
            Quaternion rotation = new Quaternion(callback.message.Rotation.X, callback.message.Rotation.Y, callback.message.Rotation.Z, callback.message.Rotation.W);

            NetworkSpawnContext.SetPendingOwner(callback.message.OwnerClientId);
            Instantiate(prefab, position, rotation);
        }
    }
}
