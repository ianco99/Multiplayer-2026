using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Factory;
using NetBanana.Factory.Events;
using Shooter.Architecture.Models;
using Shooter.View.Resources;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.View.Network
{
    public sealed class NetworkViewFactory : IDisposable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private PrefabsRegistryView PrefabsRegistryView => ServiceProvider.Instance.GetService<PrefabsRegistryView>();

        private readonly Transform root;
        private readonly Dictionary<uint, GameObject> instanceByNetworkID;
        private readonly List<GameObject> staticInstances;
        private readonly List<INetworkView> viewsBuffer;

        public NetworkViewFactory(Transform root)
        {
            this.root = root;
            instanceByNetworkID = new Dictionary<uint, GameObject>();
            staticInstances = new List<GameObject>();
            viewsBuffer = new List<INetworkView>();

            EventBus.SubscribeOnlyMainThread<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.SubscribeOnlyMainThread<NetworkObjectDespawnedEvent>(OnNetworkObjectDespawned);
        }

        public void CreateStaticViews()
        {
            CreateStaticView(NetworkTypeIDs.SESSION, NetworkService.Session);
            CreateStaticView(NetworkTypeIDs.CHAT, NetworkService.Chat);
        }

        public bool TryGetInstance(uint networkID, out GameObject instance) => instanceByNetworkID.TryGetValue(networkID, out instance);

        private void OnNetworkObjectSpawned(in NetworkObjectSpawnedEvent networkObjectSpawnedEvent)
        {
            uint networkID = networkObjectSpawnedEvent.networkID;

            if (instanceByNetworkID.ContainsKey(networkID) || !NetworkFactory.TryGetModel(networkID, out object model))
                return;

            if (!PrefabsRegistryView.TryGetPrefab(networkObjectSpawnedEvent.typeID, out GameObject prefab))
                return;

            GameObject instance = Object.Instantiate(prefab, root);
            instance.name = $"{prefab.name} {networkID}";
            instanceByNetworkID.Add(networkID, instance);
            BindViews(instance, networkID, model);
        }

        private void OnNetworkObjectDespawned(in NetworkObjectDespawnedEvent networkObjectDespawnedEvent)
        {
            if (!instanceByNetworkID.TryGetValue(networkObjectDespawnedEvent.networkID, out GameObject instance))
                return;

            instanceByNetworkID.Remove(networkObjectDespawnedEvent.networkID);
            DestroyInstance(instance);
        }

        private void CreateStaticView(int typeID, object model)
        {
            if (!PrefabsRegistryView.TryGetPrefab(typeID, out GameObject prefab) || !NetworkFactory.TryGetNetworkID(model, out uint networkID))
                return;

            GameObject instance = Object.Instantiate(prefab, root);
            instance.name = prefab.name;
            staticInstances.Add(instance);
            BindViews(instance, networkID, model);
        }

        private void DestroyInstance(GameObject instance)
        {
            if (instance == null)
                return;

            viewsBuffer.Clear();
            instance.GetComponentsInChildren(true, viewsBuffer);

            for (int i = 0; i < viewsBuffer.Count; i++)
            {
                viewsBuffer[i].Unbind();
            }

            Object.Destroy(instance);
        }

        private void BindViews(GameObject instance, uint networkID, object model)
        {
            viewsBuffer.Clear();
            instance.GetComponentsInChildren(true, viewsBuffer);

            for (int i = 0; i < viewsBuffer.Count; i++)
            {
                viewsBuffer[i].Bind(networkID, model);
            }
        }

        public void Dispose()
        {
            EventBus.UnsubscribeOnlyMainThread<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.UnsubscribeOnlyMainThread<NetworkObjectDespawnedEvent>(OnNetworkObjectDespawned);

            foreach (GameObject instance in instanceByNetworkID.Values)
            {
                DestroyInstance(instance);
            }

            for (int i = 0; i < staticInstances.Count; i++)
            {
                DestroyInstance(staticInstances[i]);
            }

            instanceByNetworkID.Clear();
            staticInstances.Clear();
        }
    }
}
