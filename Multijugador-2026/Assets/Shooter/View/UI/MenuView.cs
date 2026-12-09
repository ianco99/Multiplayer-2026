using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Matchmaking;
using NetBanana.Transport;
using Shooter.Architecture.Client;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.View.UI
{
    public sealed class MenuView : IDisposable
    {
        private const int SORTING_ORDER = 0;
        private const float TITLE_FONT = 72f;
        private const float BODY_FONT = 30f;
        private const float SMALL_FONT = 24f;
        private const float MATCH_ROW_HEIGHT = 0.12f;
        private const int MAX_LISTED_MATCHES = 8;
        private const int NO_REVISION = -1;
        private const int BYTES_PER_KILOBYTE = 1024;

        private static readonly Color backgroundColor = new Color(0.05f, 0.06f, 0.09f, 1f);

        private ClientSession ClientSession => ServiceProvider.Instance.GetService<ClientSession>();

        private readonly MenuGameplay menuGameplay;
        private readonly UIFactoryView uiFactory;
        private readonly Canvas canvas;
        private readonly TMP_InputField nameInput;
        private readonly TMP_InputField addressInput;
        private readonly TMP_InputField replayInput;
        private readonly TextMeshProUGUI transportLabel;
        private readonly TextMeshProUGUI statusText;
        private readonly RectTransform matchList;
        private readonly List<GameObject> matchRows;
        private TransportKind selectedTransport;
        private int shownMatchesRevision;
        private int shownReplaysRevision;
        private string shownDownloadPath;

        public MenuView(UIFactoryView uiFactory, Transform parent, MenuGameplay menuGameplay)
        {
            this.uiFactory = uiFactory;
            this.menuGameplay = menuGameplay;
            matchRows = new List<GameObject>();
            selectedTransport = ClientSession.GameTransport;
            shownMatchesRevision = NO_REVISION;
            shownReplaysRevision = NO_REVISION;
            shownDownloadPath = string.Empty;

            canvas = uiFactory.CreateCanvas("Menu", parent, SORTING_ORDER);
            RectTransform root = uiFactory.CreatePanel(canvas.transform, "Background", Vector2.zero, Vector2.one, backgroundColor);

            TextMeshProUGUI title = uiFactory.CreateText(root, "Title", new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.97f), TITLE_FONT, TextAlignmentOptions.Center);
            title.text = "NetBanana Arena";
            TextMeshProUGUI authorityText = uiFactory.CreateText(root, "Authority", new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.82f), SMALL_FONT, TextAlignmentOptions.Center);
            authorityText.text = $"This client plays {ClientSession.GameAuthority} matches";

            nameInput = uiFactory.CreateInputField(root, "Name", new Vector2(0.1f, 0.66f), new Vector2(0.45f, 0.73f), BODY_FONT, "Player name");
            nameInput.text = ClientSession.PlayerName;
            addressInput = uiFactory.CreateInputField(root, "Matchmaker", new Vector2(0.1f, 0.57f), new Vector2(0.45f, 0.64f), BODY_FONT, "Matchmaker address");
            addressInput.text = ClientSession.MatchmakerAddress;

            transportLabel = uiFactory.CreateButton(root, string.Empty, new Vector2(0.1f, 0.48f), new Vector2(0.45f, 0.55f), BODY_FONT, OnTransportClicked)
                .GetComponentInChildren<TextMeshProUGUI>();

            uiFactory.CreateButton(root, "Play", new Vector2(0.1f, 0.38f), new Vector2(0.27f, 0.46f), BODY_FONT, OnPlayClicked);
            uiFactory.CreateButton(root, "Spectate", new Vector2(0.28f, 0.38f), new Vector2(0.45f, 0.46f), BODY_FONT, OnSpectateClicked);
            uiFactory.CreateButton(root, "Reconnect", new Vector2(0.1f, 0.29f), new Vector2(0.27f, 0.37f), BODY_FONT, OnReconnectClicked);
            uiFactory.CreateButton(root, "Cancel", new Vector2(0.28f, 0.29f), new Vector2(0.45f, 0.37f), BODY_FONT, OnCancelClicked);

            replayInput = uiFactory.CreateInputField(root, "Replay", new Vector2(0.1f, 0.2f), new Vector2(0.35f, 0.27f), SMALL_FONT, "Replay file path (.nbreplay)");
            uiFactory.CreateButton(root, "Watch", new Vector2(0.36f, 0.2f), new Vector2(0.45f, 0.27f), BODY_FONT, OnWatchClicked);
            uiFactory.CreateButton(root, "Quit", new Vector2(0.1f, 0.08f), new Vector2(0.27f, 0.16f), BODY_FONT, OnQuitClicked);
            uiFactory.CreateButton(root, "Replays", new Vector2(0.28f, 0.08f), new Vector2(0.45f, 0.16f), BODY_FONT, OnReplaysClicked);

            statusText = uiFactory.CreateText(root, "Status", new Vector2(0.5f, 0.66f), new Vector2(0.95f, 0.73f), BODY_FONT, TextAlignmentOptions.TopLeft);
            matchList = uiFactory.CreateRect(root, "Matches", new Vector2(0.5f, 0.1f), new Vector2(0.95f, 0.61f));
            RefreshTransportLabel();
        }

        public void Tick()
        {
            statusText.text = menuGameplay.StatusText;

            if (menuGameplay.LastDownloadedReplayPath != shownDownloadPath)
            {
                shownDownloadPath = menuGameplay.LastDownloadedReplayPath;
                replayInput.text = shownDownloadPath;
            }

            if (menuGameplay.State == MenuStates.BROWSING_REPLAYS && menuGameplay.HasTicket)
            {
                if (menuGameplay.Ticket.StoredReplaysRevision != shownReplaysRevision)
                    ShowStoredReplays(menuGameplay.Ticket);

                return;
            }

            shownReplaysRevision = NO_REVISION;

            if (menuGameplay.State != MenuStates.BROWSING || !menuGameplay.HasTicket)
            {
                if (matchRows.Count > 0)
                    ClearMatchRows();

                shownMatchesRevision = NO_REVISION;
                return;
            }

            MatchmakerTicket ticket = menuGameplay.Ticket;

            if (ticket.RunningMatchesRevision != shownMatchesRevision)
                ShowMatches(ticket);
        }

        private void ShowMatches(MatchmakerTicket ticket)
        {
            shownMatchesRevision = ticket.RunningMatchesRevision;
            ClearMatchRows();
            IReadOnlyList<RunningMatchInfo> runningMatches = ticket.RunningMatches;
            int listedCount = Math.Min(runningMatches.Count, MAX_LISTED_MATCHES);

            for (int i = 0; i < listedCount; i++)
            {
                RunningMatchInfo matchInfo = runningMatches[i];
                int matchID = matchInfo.matchID;
                float top = 1f - i * MATCH_ROW_HEIGHT;
                string label = $"Match {matchID}: {matchInfo.playerNames} ({(TransportKind)matchInfo.transport}, {matchInfo.runningSeconds} s)";
                GameObject row = uiFactory.CreateButton(matchList, label, new Vector2(0f, top - MATCH_ROW_HEIGHT), new Vector2(1f, top), SMALL_FONT, () => menuGameplay.Spectate(matchID)).gameObject;
                matchRows.Add(row);
            }
        }

        private void ShowStoredReplays(MatchmakerTicket ticket)
        {
            shownReplaysRevision = ticket.StoredReplaysRevision;
            ClearMatchRows();
            IReadOnlyList<StoredReplayInfo> storedReplays = ticket.StoredReplays;
            int listedCount = Math.Min(storedReplays.Count, MAX_LISTED_MATCHES);

            for (int i = 0; i < listedCount; i++)
            {
                StoredReplayInfo replayInfo = storedReplays[storedReplays.Count - 1 - i];
                int replayID = replayInfo.replayID;
                float top = 1f - i * MATCH_ROW_HEIGHT;
                string label = $"Replay {replayID}: {replayInfo.playerNames}, {replayInfo.dateText} ({replayInfo.sizeBytes / BYTES_PER_KILOBYTE} KB)";
                GameObject row = uiFactory.CreateButton(matchList, label, new Vector2(0f, top - MATCH_ROW_HEIGHT), new Vector2(1f, top), SMALL_FONT, () => menuGameplay.DownloadStoredReplay(replayID)).gameObject;
                matchRows.Add(row);
            }
        }

        private void OnReplaysClicked()
        {
            menuGameplay.BrowseStoredReplays(nameInput.text.Trim(), addressInput.text.Trim());
        }

        private void ClearMatchRows()
        {
            for (int i = 0; i < matchRows.Count; i++)
            {
                Object.Destroy(matchRows[i]);
            }

            matchRows.Clear();
        }

        private void OnTransportClicked()
        {
            selectedTransport = selectedTransport == TransportKind.Udp ? TransportKind.Steam : TransportKind.Udp;
            RefreshTransportLabel();
        }

        private void RefreshTransportLabel()
        {
            transportLabel.text = $"Game transport: {selectedTransport}";
        }

        private void OnPlayClicked()
        {
            menuGameplay.FindMatch(nameInput.text.Trim(), addressInput.text.Trim(), selectedTransport);
        }

        private void OnSpectateClicked()
        {
            menuGameplay.BrowseMatches(nameInput.text.Trim(), addressInput.text.Trim());
        }

        private void OnReconnectClicked()
        {
            menuGameplay.Reconnect(nameInput.text.Trim(), addressInput.text.Trim());
        }

        private void OnCancelClicked()
        {
            menuGameplay.Cancel();
        }

        private void OnWatchClicked()
        {
            menuGameplay.WatchReplay(replayInput.text.Trim().Trim('"'));
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }

        public void Dispose()
        {
            if (canvas != null)
                Object.Destroy(canvas.gameObject);
        }
    }
}
