using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;

namespace Shooter.Architecture.Controllers
{
    public sealed class WeaponControllerArchitecture : IDisposable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly Dictionary<uint, TriggerState> triggerStateByPlayer;

        public WeaponControllerArchitecture()
        {
            triggerStateByPlayer = new Dictionary<uint, TriggerState>();
        }

        public void Tick(float deltaTime)
        {
            if (!NetworkService.Session.IsPlaying)
                return;

            IReadOnlyList<uint> playerNetworkIDs = PlayerRoster.PlayerNetworkIDs;

            for (int i = 0; i < playerNetworkIDs.Count; i++)
            {
                uint playerNetworkID = playerNetworkIDs[i];

                if (!NetworkAuthority.IsLocalAuthority(playerNetworkID) || !PlayerRoster.TryGetPlayer(playerNetworkID, out PlayerModel player))
                    continue;

                if (!player.IsInitialized || player.IsDead || !PlayerRoster.TryGetOwnerOf(playerNetworkID, out int ownerClientID))
                    continue;

                if (!PlayerRoster.TryGetInputOf(ownerClientID, out PlayerInputModel input))
                    continue;

                if (!triggerStateByPlayer.TryGetValue(playerNetworkID, out TriggerState triggerState))
                    triggerState = new TriggerState(input.ReloadSequence, input.SwitchSequence);

                triggerState.cooldownLeft -= deltaTime;
                HandleSwitch(player, input, ref triggerState);
                HandleReload(player, input, ref triggerState);
                HandleFire(playerNetworkID, player, input, ref triggerState);
                triggerStateByPlayer[playerNetworkID] = triggerState;
            }
        }

        private void HandleSwitch(PlayerModel player, PlayerInputModel input, ref TriggerState triggerState)
        {
            if (input.SwitchSequence == triggerState.lastSwitchSequence)
                return;

            triggerState.lastSwitchSequence = input.SwitchSequence;

            if (!player.IsGrounded)
            {
                player.AnnounceRejection(RejectionCodes.SWITCH_ONLY_GROUNDED);
                return;
            }

            if (input.RequestedWeaponIndex < 0 || input.RequestedWeaponIndex >= player.WeaponCount)
                return;

            player.SetCurrentWeapon(input.RequestedWeaponIndex);
            triggerState.cooldownLeft = 0f;
        }

        private void HandleReload(PlayerModel player, PlayerInputModel input, ref TriggerState triggerState)
        {
            if (input.ReloadSequence == triggerState.lastReloadSequence)
                return;

            triggerState.lastReloadSequence = input.ReloadSequence;

            if (player.IsGrounded)
            {
                player.AnnounceRejection(RejectionCodes.RELOAD_ONLY_AIRBORNE);
                return;
            }

            WeaponState weaponState = player.WeaponAt(player.CurrentWeaponIndex);

            if (weaponState.ammo == weaponState.magazine)
            {
                player.AnnounceRejection(RejectionCodes.MAGAZINE_FULL);
                return;
            }

            player.SetAmmo(player.CurrentWeaponIndex, weaponState.magazine);
        }

        private void HandleFire(uint playerNetworkID, PlayerModel player, PlayerInputModel input, ref TriggerState triggerState)
        {
            if (!input.IsFireHeld || triggerState.cooldownLeft > 0f)
                return;

            int weaponIndex = player.CurrentWeaponIndex;
            WeaponState weaponState = player.WeaponAt(weaponIndex);

            if (weaponState.ammo <= 0)
            {
                if (!triggerState.hasAnnouncedEmpty)
                    player.AnnounceRejection(RejectionCodes.MAGAZINE_EMPTY);

                triggerState.hasAnnouncedEmpty = true;
                return;
            }

            triggerState.hasAnnouncedEmpty = false;
            triggerState.cooldownLeft = GameTables.WeaponAt(weaponIndex).cadence;
            player.SetAmmo(weaponIndex, weaponState.ammo - 1);
            EventBus.Raise<ShotFiredEvent>(playerNetworkID, weaponIndex);
        }

        public void Dispose()
        {
            triggerStateByPlayer.Clear();
        }

        private struct TriggerState
        {
            public float cooldownLeft;
            public int lastReloadSequence;
            public int lastSwitchSequence;
            public bool hasAnnouncedEmpty;

            public TriggerState(int lastReloadSequence, int lastSwitchSequence)
            {
                cooldownLeft = 0f;
                this.lastReloadSequence = lastReloadSequence;
                this.lastSwitchSequence = lastSwitchSequence;
                hasAnnouncedEmpty = false;
            }
        }
    }
}
