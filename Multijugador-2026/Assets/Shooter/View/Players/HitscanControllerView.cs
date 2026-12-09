using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using Shooter.View.Network;
using UnityEngine;

namespace Shooter.View.Players
{
    public sealed class HitscanControllerView : IDisposable
    {
        private const int MAX_HITS = 32;

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly NetworkViewFactory networkViewFactory;
        private readonly RaycastHit[] hits;

        public HitscanControllerView(NetworkViewFactory networkViewFactory)
        {
            this.networkViewFactory = networkViewFactory;
            hits = new RaycastHit[MAX_HITS];
            EventBus.SubscribeOnlyMainThread<ShotFiredEvent>(OnShotFired);
        }

        private void OnShotFired(in ShotFiredEvent shotFiredEvent)
        {
            uint shooterNetworkID = shotFiredEvent.shooterNetworkID;

            if (!PlayerRoster.TryGetPlayer(shooterNetworkID, out PlayerModel shooter))
                return;

            WeaponData weapon = GameTables.WeaponAt(shotFiredEvent.weaponIndex);
            Vector3 origin = new Vector3(shooter.PositionX, shooter.PositionY + GameTables.Player.eyeHeight, shooter.PositionZ);
            Vector3 direction = Quaternion.Euler(shooter.Pitch, shooter.Yaw, 0f) * Vector3.forward;

            Physics.SyncTransforms();
            int hitCount = Physics.RaycastNonAlloc(origin, direction, hits, weapon.range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearestDistance = weapon.range;
            PlayerView nearestVictim = null;

            for (int i = 0; i < hitCount; i++)
            {
                PlayerView hitPlayer = hits[i].collider.GetComponentInParent<PlayerView>();

                if (hitPlayer != null && hitPlayer.NetworkID == shooterNetworkID)
                    continue;

                if (hits[i].distance >= nearestDistance)
                    continue;

                nearestDistance = hits[i].distance;
                nearestVictim = hitPlayer;
            }

            if (nearestVictim != null)
                EventBus.Raise<ShotHitEvent>(shooterNetworkID, nearestVictim.NetworkID, weapon.damage);

            shooter.PlayShotEffects(shotFiredEvent.weaponIndex, nearestDistance);
        }

        public void Dispose()
        {
            EventBus.UnsubscribeOnlyMainThread<ShotFiredEvent>(OnShotFired);
        }
    }
}
