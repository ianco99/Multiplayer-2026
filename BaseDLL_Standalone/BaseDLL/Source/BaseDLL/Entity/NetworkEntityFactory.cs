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

        private Dictionary<Type, object> creationSubscriptions;
        private MethodInfo subscribeToCreationMethod;
        private MethodInfo unsubscribeMethod;
        private MethodInfo raiseEntityRequestAcceptedMethod;

        private uint lastAssignedEntityId;

        public bool IsPersistance => false;


        public NetworkEntityFactory()
        {
            this.lastAssignedEntityId = NetworkEntity.UNASSIGNED_ENTITY_ID;

            registerEntityMethod = NetworkEntityRegistry.GetType().GetMethod(NetworkEntityRegistry.RegisterMethodName,
                BindingFlags.NonPublic | BindingFlags.Instance);

            raiseEntityCreatedMethod = GetType().GetMethod(nameof(RaiseEntityCreated), BindingFlags.NonPublic | BindingFlags.Instance);

            subscribeToCreationMethod = GetType().GetMethod(nameof(SubscribeToCreation), BindingFlags.NonPublic | BindingFlags.Instance);
            raiseEntityRequestAcceptedMethod = GetType().GetMethod(nameof(RaiseEntityRequestAccepted), BindingFlags.NonPublic | BindingFlags.Instance);
            unsubscribeMethod = typeof(EventBus).GetMethod(nameof(EventBus.UnSubscribe), BindingFlags.NonPublic | BindingFlags.Instance);

            EventBus.Subscribe<SpawnRequestAcceptedEvent>(RaiseEventAsGeneric);
        }

        private void RaiseEventAsGeneric(in SpawnRequestAcceptedEvent spawnRequestAcceptedEvent)
        {
            raiseEntityRequestAcceptedMethod.Invoke(this, new object[] { spawnRequestAcceptedEvent });
        }

        private void RaiseEntityRequestAccepted(SpawnRequestAcceptedEvent spawnRequestAcceptedEvent)
        {
            EventBus.Raise<SpawnRequestAcceptedEvent>
                (spawnRequestAcceptedEvent.networkEntityToSpawn,
                spawnRequestAcceptedEvent.spawnPosition);
        }

        private void SubscribeToCreation()
        {
            EventBus.EventCallback<SpawnRequestAcceptedEvent> callback = EventBus.SubscribeAndReturn<SpawnRequestAcceptedEvent>(SpawnEntity);

            creationSubscriptions.Add(typeof(SpawnRequestAcceptedEvent), callback);

            void SpawnEntity(in SpawnRequestAcceptedEvent callback)
            {
                CreateInstance(callback.networkEntityToSpawn, callback.spawnPosition);
            }
        }

        private void UnSubscribeToCreation()
        {
            foreach (KeyValuePair<Type, Object> methodsToUnSubscribe in creationSubscriptions)
            {
                unsubscribeMethod.MakeGenericMethod(methodsToUnSubscribe.Key).Invoke(EventBus, new object[] { methodsToUnSubscribe.Value });
            }
        }

        public void CreateInstance(int networkEntityToSpawnId, Vector3 position)
        {
            lastAssignedEntityId++;
            uint newEntityId = lastAssignedEntityId;

            raiseEntityCreatedMethod.Invoke(this, new object[] { networkEntityToSpawnId, position });
        }

        private void RaiseEntityCreated(int networkEntityToSpawnId, NetworkEntity newEntity)
        {
            EventBus.Raise<NetworkEntityCreatedEvent>(networkEntityToSpawnId, newEntity.ID, newEntity.position, newEntity.rotation);
        }

        private void EntityCreatedRegistry()
        {

        }


        public void Dispose()
        {
            UnSubscribeToCreation();
            EventBus.UnSubscribe<SpawnRequestAcceptedEvent>(RaiseEventAsGeneric);
        }
    }
}
