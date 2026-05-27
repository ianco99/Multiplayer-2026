using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;

namespace NetBanana.Entities
{
    internal class NetworkEntityFactory : IService, IDisposable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkEntityRegistry NetworkEntityRegistry => ServiceProvider.Instance.GetService<NetworkEntityRegistry>();

        private Dictionary<string, Type> entityClassNameToType;
        private Dictionary<string, Type> entityTypeNameToType;
        private Dictionary<Type, ConstructorInfo> entityConstructors;
        private MethodInfo registerEntityMethod;
        private MethodInfo raiseEntityCreatedMethod;

        private MethodInfo subscribeToCreationMethod;
        private MethodInfo unsubscribeMethod;
        private MethodInfo raiseEntityRequestAcceptedMethod;

        private uint lastAssignedEntityId;

        public bool IsPersistance => false;


        public NetworkEntityFactory()
        {
            this.lastAssignedEntityId = NetworkEntity.UNASSIGNED_ENTITY_ID;
        }

        public void CreateInstance(int networkEntityToSpawnId, Vector3 position, Quaternion rotation, int senderClientId)
        {
            lastAssignedEntityId++;
            uint newEntityId = lastAssignedEntityId;

            EventBus.Raise<NetworkEntityCreatedEvent>(networkEntityToSpawnId, newEntityId, senderClientId, position, rotation);
        }

        public void Dispose()
        {
        }
    }
}
