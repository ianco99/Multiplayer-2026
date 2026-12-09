using System;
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
    public sealed class DamageControllerArchitecture : IDisposable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        public DamageControllerArchitecture()
        {
            EventBus.Subscribe<ShotHitEvent>(OnShotHit);
            EventBus.Subscribe<DamageRequestedEvent>(OnDamageRequested);
        }

        private void OnShotHit(in ShotHitEvent shotHitEvent)
        {
            if (!PlayerRoster.TryGetOwnerOf(shotHitEvent.shooterNetworkID, out int shooterClientID))
                return;

            if (!PlayerRoster.TryGetPlayer(shotHitEvent.victimNetworkID, out PlayerModel victim) || victim.IsDead)
                return;

            victim.ReceiveDamage(shotHitEvent.damage, shooterClientID);
        }

        private void OnDamageRequested(in DamageRequestedEvent damageRequestedEvent)
        {
            uint victimNetworkID = damageRequestedEvent.victimNetworkID;

            if (!NetworkService.Session.IsPlaying || !PlayerRoster.TryGetPlayer(victimNetworkID, out PlayerModel victim) || victim.IsDead)
                return;

            bool isRemoteRequest = damageRequestedEvent.invokingClientID != NetworkAuthority.LocalClientID;

            if (isRemoteRequest && damageRequestedEvent.invokingClientID != damageRequestedEvent.attackerClientID)
            {
                NetBananaConsole.Warning($"Client {damageRequestedEvent.invokingClientID} tried to deal damage as client {damageRequestedEvent.attackerClientID}");
                return;
            }

            if (!GameTables.IsDamageOfAnyWeapon(damageRequestedEvent.amount))
            {
                NetBananaConsole.Warning($"Client {damageRequestedEvent.invokingClientID} sent damage {damageRequestedEvent.amount}, which no weapon deals");
                return;
            }

            if (PlayerRoster.TryGetOwnerOf(victimNetworkID, out int victimClientID) && victimClientID == damageRequestedEvent.attackerClientID)
                return;

            int remainingHealth = victim.Health - damageRequestedEvent.amount;

            if (remainingHealth > 0)
            {
                victim.SetHealth(remainingHealth);
                return;
            }

            victim.Kill(damageRequestedEvent.attackerClientID);
            EventBus.Raise<PlayerDiedEvent>(victimNetworkID, damageRequestedEvent.attackerClientID);
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<ShotHitEvent>(OnShotHit);
            EventBus.UnSubscribe<DamageRequestedEvent>(OnDamageRequested);
        }
    }
}
