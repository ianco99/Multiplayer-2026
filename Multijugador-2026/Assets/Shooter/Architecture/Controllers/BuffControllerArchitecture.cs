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
    public sealed class BuffControllerArchitecture : IDisposable
    {
        private const float NO_BUFF_MULTIPLIER = 1f;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly Dictionary<uint, float> buffSecondsLeftByPlayer;
        private readonly List<uint> buffedPlayerNetworkIDs;

        public BuffControllerArchitecture()
        {
            buffSecondsLeftByPlayer = new Dictionary<uint, float>();
            buffedPlayerNetworkIDs = new List<uint>();
            EventBus.Subscribe<SpeedBuffRequestedEvent>(OnSpeedBuffRequested);
        }

        public void Tick(float deltaTime)
        {
            if (!NetworkService.Session.IsPlaying)
                return;

            ResumeUntrackedBuffs();
            buffedPlayerNetworkIDs.Clear();
            buffedPlayerNetworkIDs.AddRange(buffSecondsLeftByPlayer.Keys);

            for (int i = 0; i < buffedPlayerNetworkIDs.Count; i++)
            {
                uint playerNetworkID = buffedPlayerNetworkIDs[i];

                if (!NetworkAuthority.IsLocalAuthority(playerNetworkID) || !PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player))
                {
                    buffSecondsLeftByPlayer.Remove(playerNetworkID);
                    continue;
                }

                float secondsLeft = buffSecondsLeftByPlayer[playerNetworkID] - deltaTime;

                if (secondsLeft <= 0f)
                {
                    player.SetBuff(NO_BUFF_MULTIPLIER, NO_BUFF_MULTIPLIER, 0);
                    buffSecondsLeftByPlayer.Remove(playerNetworkID);
                    continue;
                }

                buffSecondsLeftByPlayer[playerNetworkID] = secondsLeft;
                int wholeSecondsLeft = (int)Math.Ceiling(secondsLeft);

                if (wholeSecondsLeft != player.BuffSecondsLeft)
                    player.SetBuff(player.SpeedMultiplier, player.JumpMultiplier, wholeSecondsLeft);
            }
        }

        private void ResumeUntrackedBuffs()
        {
            IReadOnlyList<uint> playerNetworkIDs = PlayerRoster.PlayerNetworkIDs;

            for (int i = 0; i < playerNetworkIDs.Count; i++)
            {
                uint playerNetworkID = playerNetworkIDs[i];

                if (buffSecondsLeftByPlayer.ContainsKey(playerNetworkID) || !NetworkAuthority.IsLocalAuthority(playerNetworkID))
                    continue;

                if (PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player) && player.BuffSecondsLeft > 0)
                    buffSecondsLeftByPlayer[playerNetworkID] = player.BuffSecondsLeft;
            }
        }

        private void OnSpeedBuffRequested(in SpeedBuffRequestedEvent speedBuffRequestedEvent)
        {
            uint playerNetworkID = speedBuffRequestedEvent.playerNetworkID;

            if (!PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player) || player.IsDead)
                return;

            bool isRemoteRequest = speedBuffRequestedEvent.invokingClientID != NetworkAuthority.LocalClientID;

            if (isRemoteRequest && (!PlayerRoster.TryGetPowerUp(out uint powerUpNetworkID, out PowerUpModel powerUp) ||
                                    NetworkAuthority.AuthorityClientOf(powerUpNetworkID) != speedBuffRequestedEvent.invokingClientID))
            {
                NetBananaConsole.Warning($"Client {speedBuffRequestedEvent.invokingClientID} is not the power-up authority and cannot buff player {playerNetworkID}");
                return;
            }

            PowerUpData powerUpData = GameTables.PowerUp;
            buffSecondsLeftByPlayer[playerNetworkID] = powerUpData.duration;
            player.SetBuff(powerUpData.speedMultiplier, powerUpData.jumpMultiplier, (int)Math.Ceiling(powerUpData.duration));
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<SpeedBuffRequestedEvent>(OnSpeedBuffRequested);
        }
    }
}
