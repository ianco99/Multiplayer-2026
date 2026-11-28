using System;
using System.IO;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Authority;
using NetBanana.Connections;
using NetBanana.Session;
using Shooter.Architecture.Client.Events;
using Shooter.Architecture.Models;
using Shooter.View.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shooter.View.UI
{
    public sealed class SessionView : MonoBehaviour, INetworkView
    {
        private const int SORTING_ORDER = 30;
        private const float TITLE_FONT = 64f;
        private const float BODY_FONT = 30f;
        private const string DOWNLOADS_FOLDER_NAME = "Downloads";
        private const string REPLAYS_FOLDER_NAME = "NetBanana";

        private static readonly Color overlayColor = new Color(0f, 0f, 0f, 0.75f);

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();

        private NetworkSession session;
        private Canvas canvas;
        private RectTransform endPanel;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI detailText;
        private TextMeshProUGUI replayText;
        private Button downloadButton;

        private static string DownloadsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DOWNLOADS_FOLDER_NAME, REPLAYS_FOLDER_NAME);

        public void Bind(uint networkID, object model)
        {
            session = model as NetworkSession;
            UIFactoryView uiFactory = new UIFactoryView();
            canvas = uiFactory.CreateCanvas("Session", transform, SORTING_ORDER);
            endPanel = uiFactory.CreatePanel(canvas.transform, "End", Vector2.zero, Vector2.one, overlayColor);
            titleText = uiFactory.CreateText(endPanel, "Title", new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.8f), TITLE_FONT, TextAlignmentOptions.Center);
            detailText = uiFactory.CreateText(endPanel, "Detail", new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.6f), BODY_FONT, TextAlignmentOptions.Center);
            replayText = uiFactory.CreateText(endPanel, "Replay", new Vector2(0.1f, 0.25f), new Vector2(0.9f, 0.32f), BODY_FONT, TextAlignmentOptions.Center);
            downloadButton = uiFactory.CreateButton(endPanel, "Download replay", new Vector2(0.3f, 0.35f), new Vector2(0.49f, 0.43f), BODY_FONT, OnDownloadClicked);
            uiFactory.CreateButton(endPanel, "Back to menu", new Vector2(0.51f, 0.35f), new Vector2(0.7f, 0.43f), BODY_FONT, OnMenuClicked);
            endPanel.gameObject.SetActive(false);

            EventBus.SubscribeOnlyMainThread<ReplaySavedEvent>(OnReplaySaved);
        }

        public void Unbind()
        {
            if (session == null)
                return;

            EventBus.UnsubscribeOnlyMainThread<ReplaySavedEvent>(OnReplaySaved);
            session = null;
        }

        public void ShowConnectionClosed(string reason)
        {
            if (endPanel == null)
                return;

            endPanel.gameObject.SetActive(true);
            titleText.text = "Disconnected";
            detailText.text = reason;
        }

        private void Update()
        {
            if (session == null || !session.HasEnded)
                return;

            if (!endPanel.gameObject.activeSelf)
                ShowEnd();
        }

        private void ShowEnd()
        {
            endPanel.gameObject.SetActive(true);
            downloadButton.gameObject.SetActive(NetworkAuthority.LocalRole != PeerRole.ReplayViewer);
            bool isWinner = session.WinnerClientID == NetworkAuthority.LocalClientID;
            string winnerName = session.NameOf(session.WinnerClientID);
            titleText.text = NetworkAuthority.LocalRole == PeerRole.Player ? (isWinner ? "Victory" : "Defeat") : $"{winnerName} wins";
            detailText.text = $"{winnerName} won: {EndReasonText(session.EndReason)}";
        }

        private static string EndReasonText(int endReason)
        {
            if (endReason == ShooterEndReasons.KILL)
                return "first kill";

            if (endReason == SessionEndReasons.OPPONENT_TIMED_OUT)
                return "the opponent lost connection";

            if (endReason == SessionEndReasons.OPPONENT_LEFT)
                return "the opponent left";

            if (endReason == SessionEndReasons.RECONNECT_EXPIRED)
                return "the opponent did not come back in time";

            if (endReason == SessionEndReasons.OPPONENT_BANNED)
                return "the opponent was banned";

            return $"reason {endReason}";
        }

        private void OnDownloadClicked()
        {
            EventBus.Raise<ReplayDownloadRequestedEvent>(DownloadsFolder);
        }

        private void OnMenuClicked()
        {
            EventBus.Raise<MenuRequestedEvent>();
        }

        private void OnReplaySaved(in ReplaySavedEvent replaySavedEvent)
        {
            replayText.text = $"Saved to {replaySavedEvent.path}";
        }
    }
}
