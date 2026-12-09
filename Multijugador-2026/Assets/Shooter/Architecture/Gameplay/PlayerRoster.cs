using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Factory;
using NetBanana.Factory.Events;
using Shooter.Architecture.Models;

namespace Shooter.Architecture.Gameplay
{
    public sealed class PlayerRoster : IService, IDisposable
    {
        public bool IsPersistance => false;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();

        private readonly List<uint> playerNetworkIDs;
        private readonly Dictionary<int, uint> playerNetworkIDByOwner;
        private readonly Dictionary<int, uint> inputNetworkIDByOwner;
        private uint powerUpNetworkID;
        private bool hasPowerUp;

        public IReadOnlyList<uint> PlayerNetworkIDs => playerNetworkIDs;

        public PlayerRoster()
        {
            playerNetworkIDs = new List<uint>();
            playerNetworkIDByOwner = new Dictionary<int, uint>();
            inputNetworkIDByOwner = new Dictionary<int, uint>();
        }

        public void Init()
        {
            EventBus.Subscribe<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.Subscribe<NetworkObjectDespawnedEvent>(OnNetworkObjectDespawned);
        }

        private void OnNetworkObjectSpawned(in NetworkObjectSpawnedEvent networkObjectSpawnedEvent)
        {
            uint networkID = networkObjectSpawnedEvent.networkID;
            int ownerClientID = networkObjectSpawnedEvent.ownerClientID;

            if (networkObjectSpawnedEvent.typeID == NetworkTypeIDs.PLAYER)
            {
                playerNetworkIDs.Add(networkID);
                playerNetworkIDByOwner[ownerClientID] = networkID;
            }
            else if (networkObjectSpawnedEvent.typeID == NetworkTypeIDs.PLAYER_INPUT)
            {
                inputNetworkIDByOwner[ownerClientID] = networkID;
            }
            else if (networkObjectSpawnedEvent.typeID == NetworkTypeIDs.POWER_UP)
            {
                powerUpNetworkID = networkID;
                hasPowerUp = true;
            }
        }

        private void OnNetworkObjectDespawned(in NetworkObjectDespawnedEvent networkObjectDespawnedEvent)
        {
            uint networkID = networkObjectDespawnedEvent.networkID;
            playerNetworkIDs.Remove(networkID);
            RemoveValue(playerNetworkIDByOwner, networkID);
            RemoveValue(inputNetworkIDByOwner, networkID);

            if (hasPowerUp && powerUpNetworkID == networkID)
                hasPowerUp = false;
        }

        public bool TryGetPlayer(uint networkID, out PlayerModel player)
        {
            player = NetworkFactory.TryGetModel(networkID, out object model) ? model as PlayerModel : null;
            return player != null;
        }

        public bool TryGetPlayerOf(int ownerClientID, out uint networkID, out PlayerModel player)
        {
            player = null;
            return playerNetworkIDByOwner.TryGetValue(ownerClientID, out networkID) && TryGetPlayer(networkID, out player);
        }

        public bool TryGetInputOf(int ownerClientID, out PlayerInputModel input)
        {
            input = null;

            if (!inputNetworkIDByOwner.TryGetValue(ownerClientID, out uint networkID) || !NetworkFactory.TryGetModel(networkID, out object model))
                return false;

            input = model as PlayerInputModel;
            return input != null;
        }

        public bool TryGetOwnerOf(uint networkID, out int ownerClientID)
        {
            ownerClientID = NetworkAuthorityRegistry.NO_CLIENT_ID;

            if (!NetworkFactory.TryGetRecord(networkID, out NetworkRecord record))
                return false;

            ownerClientID = record.ownerClientID;
            return true;
        }

        public bool IsLocalPlayer(uint networkID)
        {
            return NetworkAuthority.LocalRole == PeerRole.Player && TryGetOwnerOf(networkID, out int ownerClientID) && ownerClientID == NetworkAuthority.LocalClientID;
        }

        public bool TryGetLocalPlayer(out uint networkID, out PlayerModel player)
        {
            networkID = 0;
            player = null;
            return NetworkAuthority.LocalRole == PeerRole.Player && TryGetPlayerOf(NetworkAuthority.LocalClientID, out networkID, out player);
        }

        public bool TryGetLocalInput(out PlayerInputModel input)
        {
            input = null;
            return NetworkAuthority.LocalRole == PeerRole.Player && TryGetInputOf(NetworkAuthority.LocalClientID, out input);
        }

        public bool TryGetPowerUp(out uint networkID, out PowerUpModel powerUp)
        {
            networkID = powerUpNetworkID;
            powerUp = null;

            if (!hasPowerUp || !NetworkFactory.TryGetModel(powerUpNetworkID, out object model))
                return false;

            powerUp = model as PowerUpModel;
            return powerUp != null;
        }

        private static void RemoveValue(Dictionary<int, uint> networkIDByOwner, uint networkID)
        {
            foreach (KeyValuePair<int, uint> entry in networkIDByOwner)
            {
                if (entry.Value != networkID)
                    continue;

                networkIDByOwner.Remove(entry.Key);
                return;
            }
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.UnSubscribe<NetworkObjectDespawnedEvent>(OnNetworkObjectDespawned);
        }
    }
}
