using System;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Session;
using Shooter.Architecture.Data;
using Shooter.Architecture.Events;
using Shooter.Architecture.Gameplay;
using Shooter.Architecture.Models;
using TMPro;
using UnityEngine;

namespace Shooter.View.UI
{
    public sealed class HUDView : IDisposable
    {
        private const int SORTING_ORDER = 10;
        private const float LARGE_FONT = 42f;
        private const float MEDIUM_FONT = 30f;
        private const float SMALL_FONT = 22f;
        private const float TOAST_SECONDS = 2f;
        private const float MILLISECONDS_PER_SECOND = 1000f;
        private const string CROSSHAIR = "+";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private PeerRegistry PeerRegistry => ServiceProvider.Instance.GetService<PeerRegistry>();
        private PlayerRoster PlayerRoster => ServiceProvider.Instance.GetService<PlayerRoster>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private readonly Canvas canvas;
        private readonly TextMeshProUGUI healthText;
        private readonly TextMeshProUGUI weaponText;
        private readonly TextMeshProUGUI buffText;
        private readonly TextMeshProUGUI statusText;
        private readonly TextMeshProUGUI toastText;
        private readonly TextMeshProUGUI networkText;
        private readonly TextMeshProUGUI crosshairText;
        private float toastSecondsLeft;
        private string disconnectText;

        public HUDView(UIFactoryView uiFactory, Transform parent)
        {
            disconnectText = string.Empty;
            canvas = uiFactory.CreateCanvas("HUD", parent, SORTING_ORDER);
            Transform root = canvas.transform;

            healthText = uiFactory.CreateText(root, "Health", new Vector2(0.02f, 0.02f), new Vector2(0.3f, 0.1f), LARGE_FONT, TextAlignmentOptions.BottomLeft);
            weaponText = uiFactory.CreateText(root, "Weapon", new Vector2(0.7f, 0.02f), new Vector2(0.98f, 0.1f), LARGE_FONT, TextAlignmentOptions.BottomRight);
            buffText = uiFactory.CreateText(root, "Buff", new Vector2(0.6f, 0.1f), new Vector2(0.98f, 0.16f), MEDIUM_FONT, TextAlignmentOptions.BottomRight);
            statusText = uiFactory.CreateText(root, "Status", new Vector2(0.25f, 0.9f), new Vector2(0.75f, 0.98f), MEDIUM_FONT, TextAlignmentOptions.Top);
            toastText = uiFactory.CreateText(root, "Toast", new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.38f), MEDIUM_FONT, TextAlignmentOptions.Center);
            networkText = uiFactory.CreateText(root, "Network", new Vector2(0.75f, 0.92f), new Vector2(0.99f, 0.99f), SMALL_FONT, TextAlignmentOptions.TopRight);
            crosshairText = uiFactory.CreateText(root, "Crosshair", new Vector2(0.48f, 0.47f), new Vector2(0.52f, 0.53f), LARGE_FONT, TextAlignmentOptions.Center);
            crosshairText.text = CROSSHAIR;
            toastText.color = Color.yellow;

            EventBus.SubscribeOnlyMainThread<ActionRejectedEvent>(OnActionRejected);
        }

        public void ShowDisconnect(string text)
        {
            disconnectText = text;
        }

        public void Tick(float deltaTime)
        {
            UpdateLocalPlayer();
            UpdateStatus();
            UpdateNetwork();

            toastSecondsLeft -= deltaTime;
            toastText.enabled = toastSecondsLeft > 0f;
        }

        private void UpdateLocalPlayer()
        {
            bool hasLocalPlayer = PlayerRoster.TryGetLocalPlayer(out uint playerNetworkID, out PlayerModel player) && player.IsInitialized;
            healthText.enabled = hasLocalPlayer;
            weaponText.enabled = hasLocalPlayer;
            crosshairText.enabled = hasLocalPlayer && !player.IsDead;
            buffText.enabled = hasLocalPlayer && player.BuffSecondsLeft > 0;

            if (!hasLocalPlayer)
                return;

            healthText.SetText("HP {0}", player.Health);
            WeaponState weaponState = player.WeaponAt(player.CurrentWeaponIndex);
            WeaponData weaponData = GameTables.WeaponAt(player.CurrentWeaponIndex);
            weaponText.text = $"{weaponData.displayName}  {weaponState.ammo}/{weaponState.magazine}";
            buffText.text = $"Speed x{player.SpeedMultiplier:0.0}  {player.BuffSecondsLeft} s";
        }

        private void UpdateStatus()
        {
            if (disconnectText.Length > 0)
            {
                statusText.text = disconnectText;
                return;
            }

            NetworkSession session = NetworkService.Session;
            string roleText = NetworkAuthority.LocalRole == PeerRole.Spectator ? "Spectating. " : (NetworkAuthority.LocalRole == PeerRole.ReplayViewer ? "Replay. " : string.Empty);

            if (session.Phase == SessionPhases.WAITING_FOR_PLAYERS)
                statusText.text = roleText + $"Waiting for players ({session.CountConnected(PeerRole.Player)} connected)";
            else if (session.Phase == SessionPhases.PAUSED)
                statusText.text = roleText + PauseStatus(session);
            else if (session.Phase == SessionPhases.PLAYING)
                statusText.text = roleText + PowerUpStatus();
            else
                statusText.text = string.Empty;
        }

        private static string PauseStatus(NetworkSession session)
        {
            if (session.PausedForClientID == NetworkSession.NO_CLIENT)
                return "Restoring the match";

            return $"{session.NameOf(session.PausedForClientID)} disconnected. Waiting {session.ReconnectSecondsLeft} s";
        }

        private string PowerUpStatus()
        {
            if (!PlayerRoster.TryGetPowerUp(out uint powerUpNetworkID, out PowerUpModel powerUp))
                return string.Empty;

            return powerUp.IsActive ? "Power-up available" : $"Power-up back in {powerUp.RespawnSecondsLeft} s";
        }

        private void UpdateNetwork()
        {
            if (NetworkAuthority.LocalRole == PeerRole.ReplayViewer)
            {
                networkText.text = "Replay";
                return;
            }

            if (!PeerRegistry.TryGetByClient(Peer.SERVER_CLIENT_ID, out Peer serverPeer))
            {
                networkText.text = NetworkService.IsRunning ? "Connecting..." : "Offline";
                return;
            }

            networkText.text = $"{NetworkAuthority.Mode}  RTT {serverPeer.RoundTripSeconds * MILLISECONDS_PER_SECOND:0} ms";
        }

        private void OnActionRejected(in ActionRejectedEvent actionRejectedEvent)
        {
            if (!PlayerRoster.IsLocalPlayer(actionRejectedEvent.playerNetworkID))
                return;

            toastText.text = RejectionText(actionRejectedEvent.rejectionCode);
            toastSecondsLeft = TOAST_SECONDS;
        }

        private static string RejectionText(int rejectionCode)
        {
            if (rejectionCode == RejectionCodes.RELOAD_ONLY_AIRBORNE)
                return "You can only reload while jumping";

            if (rejectionCode == RejectionCodes.SWITCH_ONLY_GROUNDED)
                return "You can only switch weapons on the ground";

            if (rejectionCode == RejectionCodes.MAGAZINE_EMPTY)
                return "Empty! Jump and press R to reload";

            if (rejectionCode == RejectionCodes.MAGAZINE_FULL)
                return "The magazine is already full";

            return $"Action rejected ({rejectionCode})";
        }

        public void Dispose()
        {
            EventBus.UnsubscribeOnlyMainThread<ActionRejectedEvent>(OnActionRejected);

            if (canvas != null)
                UnityEngine.Object.Destroy(canvas.gameObject);
        }
    }
}
