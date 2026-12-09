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

namespace Shooter.Architecture.Controllers
{
    public sealed class PowerUpControllerArchitecture : IDisposable
    {
        private const float PICKUP_DISTANCE_TOLERANCE = 2f;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private Random respawnRandom;
        private float respawnSecondsLeft;
        private float pickupRetrySecondsLeft;
        private bool isRespawnPending;
        private bool hasRequestedSpawnPoint;

        public PowerUpControllerArchitecture()
        {
            EventBus.Subscribe<PowerUpPickupRequestedEvent>(OnPowerUpPickupRequested);
        }

        public void Tick(float deltaTime)
        {
            if (!NetworkService.Session.IsPlaying || !PlayerRoster.TryGetPowerUp(out uint powerUpNetworkID, out PowerUpModel powerUp))
                return;

            if (NetworkAuthority.IsLocalAuthority(powerUpNetworkID))
                TickRespawn(powerUpNetworkID, powerUp, deltaTime);

            pickupRetrySecondsLeft -= deltaTime;

            if (powerUp.IsActive && pickupRetrySecondsLeft <= 0f)
                TryRequestPickup(powerUp);
        }

        private void OnPowerUpPickupRequested(in PowerUpPickupRequestedEvent powerUpPickupRequestedEvent)
        {
            if (!PlayerRoster.TryGetPowerUp(out uint powerUpNetworkID, out PowerUpModel powerUp) || powerUpNetworkID != powerUpPickupRequestedEvent.powerUpNetworkID)
                return;

            if (!powerUp.IsActive || powerUpPickupRequestedEvent.seenActivationCount != powerUp.ActivationCount)
                return;

            uint pickerNetworkID = powerUpPickupRequestedEvent.pickerNetworkID;

            if (!PlayerRoster.TryGetPlayer(pickerNetworkID, out PlayerModel picker) || picker.IsDead || !PlayerRoster.TryGetOwnerOf(pickerNetworkID, out int pickerClientID))
                return;

            bool isRemoteRequest = powerUpPickupRequestedEvent.invokingClientID != NetworkAuthority.LocalClientID;

            if (isRemoteRequest && powerUpPickupRequestedEvent.invokingClientID != NetworkAuthority.AuthorityClientOf(pickerNetworkID))
            {
                NetBananaConsole.Warning($"Client {powerUpPickupRequestedEvent.invokingClientID} tried to pick up the power-up for player {pickerNetworkID}");
                return;
            }

            float pickupRadius = GameTables.PowerUp.pickupRadius * PICKUP_DISTANCE_TOLERANCE;

            if (SquaredDistance(picker, powerUp) > pickupRadius * pickupRadius)
            {
                NetBananaConsole.Warning($"Player {pickerNetworkID} is too far from the power-up to pick it up");
                return;
            }

            PowerUpData powerUpData = GameTables.PowerUp;

            if (respawnRandom == null)
                respawnRandom = new Random(NetworkService.Session.MatchSeed + powerUp.ActivationCount);

            respawnSecondsLeft = powerUpData.respawnMinSeconds + (float)respawnRandom.NextDouble() * (powerUpData.respawnMaxSeconds - powerUpData.respawnMinSeconds);
            isRespawnPending = true;
            powerUp.Deactivate((int)Math.Ceiling(respawnSecondsLeft));
            NetBananaConsole.Log($"Client {pickerClientID} picked up the power-up; it respawns in {respawnSecondsLeft:0.0} s");
            picker.ApplySpeedBuff();
        }

        private void TickRespawn(uint powerUpNetworkID, PowerUpModel powerUp, float deltaTime)
        {
            if (powerUp.IsActive)
            {
                hasRequestedSpawnPoint = false;
                return;
            }

            if (hasRequestedSpawnPoint)
                return;

            if (!isRespawnPending)
                respawnSecondsLeft = powerUp.RespawnSecondsLeft;

            isRespawnPending = true;
            respawnSecondsLeft -= deltaTime;
            int wholeSecondsLeft = (int)Math.Ceiling(Math.Max(respawnSecondsLeft, 0f));

            if (wholeSecondsLeft != powerUp.RespawnSecondsLeft)
                powerUp.SetRespawnSecondsLeft(wholeSecondsLeft);

            if (respawnSecondsLeft > 0f)
                return;

            isRespawnPending = false;
            hasRequestedSpawnPoint = true;
            EventBus.Raise<PowerUpSpawnPointRequestedEvent>(powerUpNetworkID, 0);
        }

        private void TryRequestPickup(PowerUpModel powerUp)
        {
            float pickupRadius = GameTables.PowerUp.pickupRadius;
            IReadOnlyList<uint> playerNetworkIDs = PlayerRoster.PlayerNetworkIDs;

            for (int i = 0; i < playerNetworkIDs.Count; i++)
            {
                uint playerNetworkID = playerNetworkIDs[i];

                if (!NetworkAuthority.IsLocalAuthority(playerNetworkID) || !PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player) || player.IsDead)
                    continue;

                if (SquaredDistance(player, powerUp) > pickupRadius * pickupRadius)
                    continue;

                pickupRetrySecondsLeft = GameTables.PowerUp.pickupRetrySeconds;
                powerUp.RequestPickup(playerNetworkID, powerUp.ActivationCount);
                return;
            }
        }

        private static float SquaredDistance(PlayerModel player, PowerUpModel powerUp)
        {
            float deltaX = player.PositionX - powerUp.PositionX;
            float deltaZ = player.PositionZ - powerUp.PositionZ;
            float deltaY = player.PositionY - powerUp.PositionY;
            return deltaX * deltaX + deltaY * deltaY + deltaZ * deltaZ;
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<PowerUpPickupRequestedEvent>(OnPowerUpPickupRequested);
        }
    }
}
