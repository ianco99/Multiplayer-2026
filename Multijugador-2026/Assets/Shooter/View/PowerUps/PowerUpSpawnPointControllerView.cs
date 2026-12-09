using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Logs;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.Arena;
using UnityEngine;
using UnityEngine.AI;
using Random = System.Random;

namespace Shooter.View.PowerUps
{
    public sealed class PowerUpSpawnPointControllerView : IDisposable
    {
        private const float SAMPLE_DISTANCE = 2f;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly ArenaBuilderView arenaBuilderView;
        private readonly NavMeshPath path;
        private string mapID;
        private Random spawnRandom;

        public PowerUpSpawnPointControllerView(ArenaBuilderView arenaBuilderView)
        {
            this.arenaBuilderView = arenaBuilderView;
            path = new NavMeshPath();
            mapID = string.Empty;
            EventBus.SubscribeOnlyMainThread<PowerUpSpawnPointRequestedEvent>(OnPowerUpSpawnPointRequested);
        }

        public void SetMap(string mapID)
        {
            this.mapID = mapID;
        }

        private void OnPowerUpSpawnPointRequested(in PowerUpSpawnPointRequestedEvent powerUpSpawnPointRequestedEvent)
        {
            uint powerUpNetworkID = powerUpSpawnPointRequestedEvent.powerUpNetworkID;

            if (!NetworkAuthority.IsLocalAuthority(powerUpNetworkID) || !PlayerRoster.TryGetPowerUp(out uint rosterNetworkID, out PowerUpModel powerUp))
                return;

            if (spawnRandom == null)
                spawnRandom = new Random(NetworkService.Session.MatchSeed + powerUp.ActivationCount);

            PowerUpData powerUpData = GameTables.PowerUp;
            Vector3 spawnPoint = TryFindReachablePoint(powerUpData.spawnAttempts, out Vector3 reachablePoint) ? reachablePoint : FallbackPoint();
            powerUp.Activate(spawnPoint.x, spawnPoint.y + powerUpData.hoverHeight, spawnPoint.z);
            NetBananaConsole.Log($"Power-up {powerUpNetworkID} appeared at {spawnPoint}");
        }

        private bool TryFindReachablePoint(int attempts, out Vector3 reachablePoint)
        {
            reachablePoint = Vector3.zero;
            IReadOnlyList<ArenaBlockData> spawnPoints = GameTables.SpawnPointsOf(mapID);

            if (!arenaBuilderView.HasFloor || spawnPoints.Count == 0)
                return false;

            Bounds floor = arenaBuilderView.FloorBounds;
            Vector3 pathStart = new Vector3(spawnPoints[0].positionX, spawnPoints[0].positionY, spawnPoints[0].positionZ);

            if (!NavMesh.SamplePosition(pathStart, out NavMeshHit startHit, SAMPLE_DISTANCE, NavMesh.AllAreas))
                return false;

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                float x = Mathf.Lerp(floor.min.x, floor.max.x, (float)spawnRandom.NextDouble());
                float z = Mathf.Lerp(floor.min.z, floor.max.z, (float)spawnRandom.NextDouble());
                Vector3 candidate = new Vector3(x, floor.max.y, z);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit candidateHit, SAMPLE_DISTANCE, NavMesh.AllAreas))
                    continue;

                if (!NavMesh.CalculatePath(startHit.position, candidateHit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;

                reachablePoint = candidateHit.position;
                return true;
            }

            return false;
        }

        private Vector3 FallbackPoint()
        {
            NetBananaConsole.Warning("No reachable power-up point found on the NavMesh; using the arena center");
            Bounds floor = arenaBuilderView.FloorBounds;
            return new Vector3(floor.center.x, floor.max.y, floor.center.z);
        }

        public void Dispose()
        {
            EventBus.UnsubscribeOnlyMainThread<PowerUpSpawnPointRequestedEvent>(OnPowerUpSpawnPointRequested);
        }
    }
}
