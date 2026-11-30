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
            bool isPlaying = NetworkService.Session.IsPlaying;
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
                    triggerState = new TriggerState(input, player.WeaponCount);

                if (!isPlaying)
                {
                    triggerState.DiscardRequests(input);
                    triggerStateByPlayer[playerNetworkID] = triggerState;
                    continue;
                }

                triggerState.TickCooldowns(deltaTime);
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
            int requestedWeaponIndex = input.RequestedWeaponIndex;

            if (requestedWeaponIndex < 0 || requestedWeaponIndex >= player.WeaponCount || requestedWeaponIndex == player.CurrentWeaponIndex)
                return;

            if (!player.IsGrounded)
            {
                player.AnnounceRejection(RejectionCodes.SWITCH_ONLY_GROUNDED);
                return;
            }

            player.SetCurrentWeapon(requestedWeaponIndex);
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
            bool isClicked = input.FireSequence != triggerState.lastFireSequence;
            triggerState.lastFireSequence = input.FireSequence;
            int weaponIndex = player.CurrentWeaponIndex;

            if ((!input.IsFireHeld && !isClicked) || triggerState.cooldownLeftByWeapon[weaponIndex] > 0f)
                return;

            WeaponState weaponState = player.WeaponAt(weaponIndex);

            if (weaponState.ammo <= 0)
            {
                if (!triggerState.hasAnnouncedEmpty)
                    player.AnnounceRejection(RejectionCodes.MAGAZINE_EMPTY);

                triggerState.hasAnnouncedEmpty = true;
                return;
            }

            triggerState.hasAnnouncedEmpty = false;
            triggerState.cooldownLeftByWeapon[weaponIndex] = GameTables.WeaponAt(weaponIndex).cadence;
            player.SetAmmo(weaponIndex, weaponState.ammo - 1);
            EventBus.Raise<ShotFiredEvent>(playerNetworkID, weaponIndex);
        }

        public void Dispose()
        {
            triggerStateByPlayer.Clear();
        }

        private struct TriggerState
        {
            public float[] cooldownLeftByWeapon;
            public int lastReloadSequence;
            public int lastSwitchSequence;
            public int lastFireSequence;
            public bool hasAnnouncedEmpty;

            public TriggerState(PlayerInputModel input, int weaponCount)
            {
                cooldownLeftByWeapon = new float[weaponCount];
                lastReloadSequence = input.ReloadSequence;
                lastSwitchSequence = input.SwitchSequence;
                lastFireSequence = input.FireSequence;
                hasAnnouncedEmpty = false;
            }

            public void TickCooldowns(float deltaTime)
            {
                for (int i = 0; i < cooldownLeftByWeapon.Length; i++)
                {
                    cooldownLeftByWeapon[i] -= deltaTime;
                }
            }

            public void DiscardRequests(PlayerInputModel input)
            {
                lastReloadSequence = input.ReloadSequence;
                lastSwitchSequence = input.SwitchSequence;
                lastFireSequence = input.FireSequence;
            }
        }
    }
}
