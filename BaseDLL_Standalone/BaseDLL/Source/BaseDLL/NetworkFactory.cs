using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages;
using NetBanana.Packets;
using System.Collections.Generic;
using System.Net;

namespace NetBanana
{
    public delegate INetworkObject NetworkObjectSpawner(int networkId, int ownerClientId, byte[] initialState);

    public class NetworkFactory : IService
    {
        public bool IsPersistance => true;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private Dictionary<int, NetworkObjectSpawner> _spawners = new Dictionary<int, NetworkObjectSpawner>();
        private Dictionary<int, INetworkObject> _objects = new Dictionary<int, INetworkObject>();
        private Dictionary<int, List<int>> _objectsByOwner = new Dictionary<int, List<int>>();
        private int _nextNetworkId = 0;

        public void RegisterObjectType(int typeId, NetworkObjectSpawner spawner)
        {
            _spawners[typeId] = spawner;
        }

        public void UnregisterObjectType(int typeId)
        {
            _spawners.Remove(typeId);
        }

        public bool TryGet(int networkId, out INetworkObject obj)
        {
            return _objects.TryGetValue(networkId, out obj);
        }

        public void RequestSpawn(int typeId, byte[] initialState)
        {
            int myId = ServiceProvider.Instance.GetService<ClientManager>().MyID;
            NetworkPacket packet = PacketFactory.BuildSpawnRequest(typeId, initialState, myId);
            NetworkService.SendToServer(packet);
            if (_spawners.ContainsKey(typeId) && !_objects.ContainsKey(myId))
            {
                INetworkObject obj = _spawners[typeId](myId, myId, initialState);
                StoreObject(obj, myId, myId);
            }
        }

        public void HandleIncomingSpawnRequest(NetSpawnRequest msg, int senderClientId)
        {
            NetBananaConsole.Error($"Spawn request incomed for {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            if (NetworkService.IsServer) return;
            NetBananaConsole.Error($"I'm not server {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            if (!_spawners.ContainsKey(msg.TypeId)) return;
            NetBananaConsole.Error($"I have a spawner {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            int networkId = senderClientId;
            if (_objects.ContainsKey(networkId)) return;
            NetBananaConsole.Error($"I know the object to spawn {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            INetworkObject obj = _spawners[msg.TypeId](networkId, senderClientId, msg.InitialState);
            NetBananaConsole.Error($"object has been found {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            StoreObject(obj, networkId, senderClientId);
            NetBananaConsole.Error($"object has been stored {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
            EventBus.Raise<ObjectSpawnedEvent>(obj);
            NetBananaConsole.Error($"object event has been raised {msg.TypeId}, {msg.packetType}, {msg.InitialState} ");
        }

        public void RequestDespawn(int networkId)
        {
            int myId = ServiceProvider.Instance.GetService<ClientManager>().MyID;
            NetworkPacket packet = PacketFactory.BuildDespawnRequest(networkId, myId);
            NetworkService.SendToServer(packet);
        }

        public void ServerDespawn(int networkId)
        {
            if (!NetworkService.IsServer) return;
            if (!_objects.ContainsKey(networkId)) return;
            BroadcastDespawn(networkId);
            RemoveObject(networkId);
        }

        public int ServerSpawn(int typeId, int ownerClientId, byte[] initialState)
        {
            if (!NetworkService.IsServer) return -1;
            if (!_spawners.ContainsKey(typeId)) return -1;
            int networkId = _nextNetworkId++;
            NetBananaConsole.Error($"[ServerSpawn] typeId={typeId} networkId={networkId} ownerClientId={ownerClientId}");
            INetworkObject obj = _spawners[typeId](networkId, ownerClientId, initialState);
            StoreObject(obj, networkId, ownerClientId);
            BroadcastSpawnApproval(networkId, typeId, ownerClientId, initialState);
            return networkId;
        }

        public void HandleSpawnRequest(NetSpawnRequest msg, IPEndPoint senderIp)
        {
            if (!_spawners.ContainsKey(msg.TypeId)) return;

            int senderClientId = 0;
            ServerManager._ipToId.TryGetValue(senderIp, out senderClientId);

            int networkId = _nextNetworkId++;
            NetBananaConsole.Error($"[HandleSpawnRequest] typeId={msg.TypeId} networkId={networkId} senderClientId={senderClientId} ip={senderIp}");

            INetworkObject obj = _spawners[msg.TypeId](networkId, senderClientId, msg.InitialState);
            StoreObject(obj, networkId, senderClientId);

            BroadcastSpawnApproval(networkId, msg.TypeId, senderClientId, msg.InitialState);
        }

        public void HandleSpawnApproval(NetSpawnApproval msg)
        {
            NetBananaConsole.Error($"[HandleSpawnApproval] networkId={msg.NetworkId} typeId={msg.TypeId} ownerClientId={msg.OwnerClientId} spawnerExists={_spawners.ContainsKey(msg.TypeId)} alreadyExists={_objects.ContainsKey(msg.NetworkId)}");
            if (!_spawners.ContainsKey(msg.TypeId)) return;
            if (_objects.ContainsKey(msg.NetworkId)) return;

            INetworkObject obj = _spawners[msg.TypeId](msg.NetworkId, msg.OwnerClientId, msg.InitialState);
            StoreObject(obj, msg.NetworkId, msg.OwnerClientId);

            BroadcastSpawnApproval(msg.NetworkId, msg.TypeId, msg.OwnerClientId, msg.InitialState);
            EventBus.Raise<ObjectSpawnedEvent>(obj);
        }

        public void HandleDespawnRequest(NetDespawnRequest msg, IPEndPoint senderIp)
        {
            if (!_objects.ContainsKey(msg.NetworkId)) return;

            int senderClientId = 0;
            ServerManager._ipToId.TryGetValue(senderIp, out senderClientId);

            if (_objects[msg.NetworkId].OwnerClientId != senderClientId) return;

            BroadcastDespawn(msg.NetworkId);
        }

        public void HandleDespawn(NetDespawn msg)
        {
            RemoveObject(msg.NetworkId);
            EventBus.Raise<ObjectDespawnedEvent>(msg.NetworkId);
        }

        public void HandleClientRemoved(in ClientRemovedEvent evt)
        {
            if (!_objectsByOwner.ContainsKey(evt.ClientId)) return;

            List<int> ownedIds = new List<int>(_objectsByOwner[evt.ClientId]);
            foreach (int networkId in ownedIds)
            {
                BroadcastDespawn(networkId);
            }
        }

        private void StoreObject(INetworkObject obj, int networkId, int ownerClientId)
        {
            _objects[networkId] = obj;

            if (!_objectsByOwner.ContainsKey(ownerClientId))
            {
                _objectsByOwner[ownerClientId] = new List<int>();
            }
            _objectsByOwner[ownerClientId].Add(networkId);
        }

        private void RemoveObject(int networkId)
        {
            if (!_objects.ContainsKey(networkId)) return;

            int ownerClientId = _objects[networkId].OwnerClientId;
            _objects.Remove(networkId);

            if (_objectsByOwner.ContainsKey(ownerClientId))
            {
                _objectsByOwner[ownerClientId].Remove(networkId);
            }
        }

        private void BroadcastSpawnApproval(int networkId, int typeId, int ownerClientId, byte[] initialState)
        {
            foreach (KeyValuePair<int, Client> kv in NetworkService.Connections)
            {
                if (kv.Value.ipEndPoint == null) continue;
                NetworkPacket packet = PacketFactory.BuildSpawnApproval(networkId, typeId, ownerClientId, initialState, kv.Key);
                NetworkService.SendToConnection(packet, kv.Value.ipEndPoint);
            }
        }

        private void BroadcastDespawn(int networkId)
        {
            foreach (KeyValuePair<int, Client> kv in NetworkService.Connections)
            {
                if (kv.Value.ipEndPoint == null) continue;
                NetworkPacket packet = PacketFactory.BuildDespawn(networkId, kv.Key);
                NetworkService.SendToConnection(packet, kv.Value.ipEndPoint);
            }
        }
    }
}
