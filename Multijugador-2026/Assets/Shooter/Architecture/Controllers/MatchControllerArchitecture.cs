using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Factory;
using NetBanana.Factory.Events;
using NetBanana.Logs;
using NetBanana.Session;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;

namespace Shooter.Architecture.Controllers
{
    public sealed class MatchControllerArchitecture : IDisposable
    {
        private const int PLAYERS_PER_MATCH = 2;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly List<int> playerClientIDs;
        private string mapID;
        private int lastPhase;
        private bool hasSpawnedMatchObjects;
        private bool isPowerUpDecisionPending;

        public MatchControllerArchitecture()
        {
            playerClientIDs = new List<int>();
            mapID = string.Empty;
            lastPhase = SessionPhases.WAITING_FOR_PLAYERS;

            EventBus.Subscribe<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        public void SetMap(string mapID)
        {
            this.mapID = mapID;
        }

        public void Tick()
        {
            if (isPowerUpDecisionPending)
                TryHostPowerUp();

            int phase = NetworkService.Session.Phase;

            if (phase == lastPhase)
                return;

            int previousPhase = lastPhase;
            lastPhase = phase;
            EventBus.Raise<MatchPhaseChangedEvent>(previousPhase, phase);

            if (phase == SessionPhases.PLAYING)
                SpawnMatchObjects();
        }

        private void OnNetworkObjectSpawned(in NetworkObjectSpawnedEvent networkObjectSpawnedEvent)
        {
            if (NetworkAuthority.IsServer || NetworkAuthority.Mode != NetworkAuthorityMode.ClientAuthoritative)
                return;

            if (networkObjectSpawnedEvent.ownerClientID != NetworkAuthority.LocalClientID)
                return;

            if (networkObjectSpawnedEvent.typeID == NetworkTypeIDs.PLAYER)
            {
                string localName = NetworkService.Session.NameOf(NetworkAuthority.LocalClientID);
                InitializePlayer(networkObjectSpawnedEvent.networkID, localName, SpawnIndexOf(NetworkAuthority.LocalClientID));
                return;
            }

            if (networkObjectSpawnedEvent.typeID == NetworkTypeIDs.POWER_UP)
                EventBus.Raise<PowerUpSpawnPointRequestedEvent>(networkObjectSpawnedEvent.networkID, 0);
        }

        private void OnPlayerDied(in PlayerDiedEvent playerDiedEvent)
        {
            if (!NetworkAuthority.IsLocalAuthority(playerDiedEvent.victimNetworkID))
                return;

            NetBananaConsole.Log($"Player {playerDiedEvent.victimNetworkID} was killed by client {playerDiedEvent.killerClientID}");
            NetworkService.Session.DeclareWinner(playerDiedEvent.killerClientID, ShooterEndReasons.KILL);
        }

        private void SpawnMatchObjects()
        {
            if (hasSpawnedMatchObjects)
                return;

            if (NetworkAuthority.IsServer && NetworkAuthority.Mode == NetworkAuthorityMode.ServerAuthoritative)
            {
                hasSpawnedMatchObjects = true;
                SpawnForAllPlayers();
                return;
            }

            if (NetworkAuthority.IsServer || NetworkAuthority.Mode != NetworkAuthorityMode.ClientAuthoritative || NetworkAuthority.LocalRole != PeerRole.Player)
                return;

            hasSpawnedMatchObjects = true;
            NetworkFactory.RequestSpawn(NetworkTypeIDs.PLAYER);
            NetworkFactory.RequestSpawn(NetworkTypeIDs.PLAYER_INPUT);
            isPowerUpDecisionPending = true;
            TryHostPowerUp();
        }

        private void TryHostPowerUp()
        {
            CollectPlayerClientIDs();

            if (playerClientIDs.Count < PLAYERS_PER_MATCH)
                return;

            isPowerUpDecisionPending = false;

            if (playerClientIDs[0] != NetworkAuthority.LocalClientID || PlayerRoster.TryGetPowerUp(out uint existingNetworkID, out PowerUpModel existingPowerUp))
                return;

            NetBananaConsole.Log($"Client {NetworkAuthority.LocalClientID} hosts the power-up");
            NetworkFactory.RequestSpawn(NetworkTypeIDs.POWER_UP);
        }

        private void SpawnForAllPlayers()
        {
            CollectPlayerClientIDs();

            for (int i = 0; i < playerClientIDs.Count; i++)
            {
                int clientID = playerClientIDs[i];
                uint playerNetworkID = NetworkFactory.Spawn(NetworkTypeIDs.PLAYER, clientID);
                InitializePlayer(playerNetworkID, NetworkService.Session.NameOf(clientID), i);
                NetworkFactory.Spawn(NetworkTypeIDs.PLAYER_INPUT, clientID);
            }

            uint powerUpNetworkID = NetworkFactory.Spawn(NetworkTypeIDs.POWER_UP, Peer.SERVER_CLIENT_ID);
            EventBus.Raise<PowerUpSpawnPointRequestedEvent>(powerUpNetworkID, 0);
        }

        private void InitializePlayer(uint playerNetworkID, string displayName, int spawnIndex)
        {
            if (!PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player))
                return;

            IReadOnlyList<ArenaBlockData> spawnPoints = GameTables.SpawnPointsOf(mapID);

            if (spawnPoints.Count == 0)
                throw new BrokenGameDataException($"Map {mapID} has no rows of kind {ArenaBlockData.SPAWN_KIND} in {TableNames.ARENA_BLOCKS_TABLE_NAME}");

            ArenaBlockData spawnPoint = spawnPoints[spawnIndex % spawnPoints.Count];
            IReadOnlyList<WeaponData> weapons = GameTables.Weapons;
            WeaponState[] weaponStates = new WeaponState[weapons.Count];

            for (int i = 0; i < weapons.Count; i++)
            {
                weaponStates[i] = new WeaponState(weapons[i].magazine, weapons[i].magazine);
            }

            player.Initialize(displayName, GameTables.Player.health, weaponStates, spawnIndex, spawnPoint.positionX, spawnPoint.positionY, spawnPoint.positionZ, spawnPoint.yaw);
        }

        private int SpawnIndexOf(int clientID)
        {
            CollectPlayerClientIDs();
            int spawnIndex = playerClientIDs.IndexOf(clientID);
            return spawnIndex < 0 ? 0 : spawnIndex;
        }

        private void CollectPlayerClientIDs()
        {
            playerClientIDs.Clear();
            IReadOnlyList<SessionPeer> peers = NetworkService.Session.Peers;

            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].role == (int)PeerRole.Player)
                    playerClientIDs.Add(peers[i].clientID);
            }

            playerClientIDs.Sort();
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<NetworkObjectSpawnedEvent>(OnNetworkObjectSpawned);
            EventBus.UnSubscribe<PlayerDiedEvent>(OnPlayerDied);
        }
    }
}
