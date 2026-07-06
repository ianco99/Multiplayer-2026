using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using System;
using System.Collections.Generic;

namespace NetBanana.Entities
{
    internal class NetworkEntityRegistry : IService
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public bool IsPersistance => false;

        private Dictionary<uint, NetworkEntity> networkEntities;
        private Dictionary<Type, List<uint>> networkEntityIdsPerType;

        public NetworkEntityRegistry()
        {
            networkEntities = new Dictionary<uint, NetworkEntity>();
            networkEntityIdsPerType = new Dictionary<Type, List<uint>>();
        }

        public NetworkEntity this[uint ID] => networkEntities[ID];

        public bool TryGetOwner(uint ID, out int ownerClientId)
        {
            if (networkEntities.TryGetValue(ID, out NetworkEntity entity))
            {
                ownerClientId = entity.OwnerClientId;
                return true;
            }

            ownerClientId = -1;
            return false;
        }

        public void Register(NetworkEntity entity)
        {
            networkEntities.Add(entity.ID, entity);
        }

        public void Unregister(NetworkEntity entity)
        {
            if (networkEntities.ContainsKey(entity.ID))
            {
                EventBus.Raise<NetworkEntityDestroyedEvent>(entity.ID);
                networkEntities.Remove(entity.ID);
            }
        }
    }
}
