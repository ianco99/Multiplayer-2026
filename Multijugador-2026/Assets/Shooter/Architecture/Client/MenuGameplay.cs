using System;
using System.IO;
using ianco99.ToolBox.Blueprints;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Disconnects;
using NetBanana.Disconnects.Events;
using NetBanana.Handshake;
using NetBanana.Handshake.Events;
using NetBanana.Matchmaking;
using NetBanana.Matchmaking.Events;
using NetBanana.Ping.Events;
using NetBanana.Replay;
using NetBanana.Transport;
using Shooter.Architecture.Client.Events;
using Shooter.Architecture.Data;

namespace Shooter.Architecture.Client
{
    public sealed class MenuGameplay : IDisposable
    {
        private const string DOWNLOADS_FOLDER_NAME = "Downloads";
        private const string NETBANANA_FOLDER_NAME = "NetBanana";
        private const string STORED_REPLAY_FILE_FORMAT = "stored_replay_{0}{1}";

        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private MatchmakerClient MatchmakerClient => ServiceProvider.Instance.GetService<MatchmakerClient>();
        private ClientSession ClientSession => ServiceProvider.Instance.GetService<ClientSession>();
        private GameTables GameTables => ServiceProvider.Instance.GetService<GameTables>();

        private int state;
        private string statusText;
        private string lastDownloadedReplayPath;

        public int State => state;
        public string StatusText => statusText;
        public string LastDownloadedReplayPath => lastDownloadedReplayPath;
        public bool HasTicket => MatchmakerClient.HasTicket;
        public MatchmakerTicket Ticket => MatchmakerClient.Ticket;

        public MenuGameplay(string blueprintsFolder)
        {
            state = MenuStates.IDLE;
            statusText = string.Empty;
            lastDownloadedReplayPath = string.Empty;

            ServiceProvider.Instance.AddService<EventBus>(new EventBus());
            ServiceProvider.Instance.AddService<TaskerScheduler>(new TaskerScheduler());
            ServiceProvider.Instance.AddService<BlueprintFieldsCache>(new BlueprintFieldsCache());
            ServiceProvider.Instance.AddService<BlueprintRegistry>(new BlueprintRegistry(blueprintsFolder));
            ServiceProvider.Instance.AddService<BlueprintBinder>(new BlueprintBinder());
            ServiceProvider.Instance.AddService<GameTables>(new GameTables());
            ServiceProvider.Instance.AddService<ClientSession>(new ClientSession());
            ServiceProvider.Instance.AddService<NetworkService>(new NetworkService(new NetworkSettings()));
            ServiceProvider.Instance.AddService<MatchmakerClient>(new MatchmakerClient());
        }

        public void Init()
        {
            NetworkService.Settings.LoadFromTable();
            NetworkService.Init();
            GameTables.Init();
            ClientSession.Configure(GameTables.ClientConfig);
            statusText = ClientSession.LastMessage;
            ClientSession.SetLastMessage(string.Empty);

            EventBus.Subscribe<HandshakeRejectedEvent>(OnHandshakeRejected);
            EventBus.Subscribe<ConnectionLostEvent>(OnConnectionLost);
            EventBus.Subscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
            EventBus.Subscribe<StoredReplayDownloadedEvent>(OnStoredReplayDownloaded);
        }

        public void LateInit()
        {
            NetworkService.LateInit();
        }

        public void FindMatch(string playerName, string matchmakerAddress, TransportKind gameTransport)
        {
            ConnectToMatchmaker(playerName, matchmakerAddress, gameTransport, HandshakePurpose.Play, "Connecting to the matchmaker");
        }

        public void BrowseMatches(string playerName, string matchmakerAddress)
        {
            ConnectToMatchmaker(playerName, matchmakerAddress, ClientSession.GameTransport, HandshakePurpose.Spectate, "Asking for running matches");
        }

        public void Reconnect(string playerName, string matchmakerAddress)
        {
            ConnectToMatchmaker(playerName, matchmakerAddress, ClientSession.GameTransport, HandshakePurpose.Reconnect, "Looking for your match");
        }

        public void BrowseStoredReplays(string playerName, string matchmakerAddress)
        {
            ConnectToMatchmaker(playerName, matchmakerAddress, ClientSession.GameTransport, HandshakePurpose.BrowseReplays, "Asking for stored replays");
        }

        public void DownloadStoredReplay(int replayID)
        {
            if (!MatchmakerClient.HasTicket)
                return;

            statusText = $"Downloading replay {replayID}";
            MatchmakerClient.Ticket.RequestStoredReplay(replayID);
        }

        public void Spectate(int matchID)
        {
            if (!MatchmakerClient.HasTicket)
                return;

            statusText = $"Joining match {matchID} as a spectator";
            MatchmakerClient.Ticket.RequestSpectate(matchID);
        }

        public void Cancel()
        {
            NetworkService.Disconnect(DisconnectReason.Quit);
            state = MenuStates.IDLE;
            statusText = "Cancelled";
        }

        public void WatchReplay(string replayPath)
        {
            if (!File.Exists(replayPath))
            {
                statusText = $"Replay not found: {replayPath}";
                return;
            }

            ReplayFile replayFile = ReplayFile.Read(replayPath);
            ClientSession.SetReplayToWatch(replayPath);
            EventBus.Raise<ArenaRequestedEvent>(SceneOf(replayFile.MapID));
        }

        public void Tick(float deltaTime)
        {
            NetworkService.PullNetwork();
            EventBus.Tick(deltaTime);
            UpdateFromTicket();
            NetworkService.PushNetwork(deltaTime);
        }

        private void OnHandshakeRejected(in HandshakeRejectedEvent handshakeRejectedEvent)
        {
            state = MenuStates.REJECTED;
            statusText = $"Rejected ({(HandshakeRejectReason)handshakeRejectedEvent.reason}): {handshakeRejectedEvent.text}";
        }

        private void OnConnectionLost(in ConnectionLostEvent connectionLostEvent)
        {
            if (state == MenuStates.MATCH_FOUND)
                return;

            state = MenuStates.LOST_CONNECTION;
            statusText = $"Could not reach the matchmaker at {ClientSession.MatchmakerAddress}:{ClientSession.MatchmakerPort} ({ClientSession.MatchmakerTransport})";
        }

        private void OnStoredReplayDownloaded(in StoredReplayDownloadedEvent storedReplayDownloadedEvent)
        {
            if (!MatchmakerClient.TryGetStoredReplay(storedReplayDownloadedEvent.replayID, out byte[] data))
                return;

            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DOWNLOADS_FOLDER_NAME, NETBANANA_FOLDER_NAME);
            Directory.CreateDirectory(folder);
            lastDownloadedReplayPath = Path.Combine(folder, string.Format(STORED_REPLAY_FILE_FORMAT, storedReplayDownloadedEvent.replayID, ReplayFile.FILE_EXTENSION));
            File.WriteAllBytes(lastDownloadedReplayPath, data);
            statusText = $"Replay saved to {lastDownloadedReplayPath}. Press Watch to play it";
        }

        private void OnDisconnectedByServer(in DisconnectedByServerEvent disconnectedByServerEvent)
        {
            if (state == MenuStates.MATCH_FOUND)
                return;

            state = MenuStates.LOST_CONNECTION;
            statusText = $"The matchmaker closed the connection ({(DisconnectReason)disconnectedByServerEvent.reason}) {disconnectedByServerEvent.text}";
        }

        private void ConnectToMatchmaker(string playerName, string matchmakerAddress, TransportKind gameTransport, HandshakePurpose purpose, string connectingText)
        {
            if (NetworkService.IsRunning)
                NetworkService.Disconnect(DisconnectReason.Quit);

            ClientSession.SetIdentity(playerName, matchmakerAddress, gameTransport);
            MatchmakerClient.Connect(NetworkStartSettings.ForMatchmaker(ClientSession.MatchmakerTransport, matchmakerAddress, ClientSession.MatchmakerPort,
                playerName, ClientSession.GameAuthority, gameTransport, purpose));
            state = MenuStates.CONNECTING;
            statusText = connectingText;
        }

        private void UpdateFromTicket()
        {
            if (!MatchmakerClient.HasTicket || state == MenuStates.MATCH_FOUND || state == MenuStates.IDLE)
                return;

            MatchmakerTicket ticket = MatchmakerClient.Ticket;

            if (ticket.Status == TicketStatuses.WAITING && state == MenuStates.CONNECTING && ticket.Purpose == (int)HandshakePurpose.BrowseReplays)
            {
                state = MenuStates.BROWSING_REPLAYS;
                ticket.RequestStoredReplays();
                return;
            }

            if (state == MenuStates.BROWSING_REPLAYS && ticket.Status != TicketStatuses.REJECTED)
            {
                if (ticket.StoredReplaysRevision > 0 && lastDownloadedReplayPath.Length == 0 && statusText.StartsWith("Asking", StringComparison.Ordinal))
                    statusText = $"{ticket.StoredReplays.Count} stored replays";

                return;
            }

            if (ticket.Status == TicketStatuses.WAITING && state == MenuStates.CONNECTING && ticket.Purpose == (int)HandshakePurpose.Spectate)
            {
                state = MenuStates.BROWSING;
                ticket.RequestRunningMatches();
                return;
            }

            if (ticket.Status == TicketStatuses.QUEUED)
            {
                state = MenuStates.QUEUED;
                statusText = $"{ticket.Message} ({ticket.QueuedPlayers} in the {ClientSession.GameAuthority} / {ClientSession.GameTransport} queue)";
                return;
            }

            if (ticket.Status == TicketStatuses.BROWSING)
            {
                state = MenuStates.BROWSING;
                statusText = $"{ticket.RunningMatches.Count} running {ClientSession.GameAuthority} matches";
                return;
            }

            if (ticket.Status == TicketStatuses.REJECTED)
            {
                state = MenuStates.REJECTED;
                statusText = ticket.Message;
                return;
            }

            if (ticket.Status == TicketStatuses.MATCH_FOUND)
                OnMatchFound(ticket);
        }

        private void OnMatchFound(MatchmakerTicket ticket)
        {
            string serverAddress = ticket.ServerAddress.Length > 0 ? ticket.ServerAddress : ClientSession.MatchmakerAddress;
            ClientSession.SetPendingMatch(serverAddress, ticket.ServerPort, (TransportKind)ticket.ServerTransport, ticket.MatchID, ticket.MapID, (HandshakePurpose)ticket.Purpose);
            state = MenuStates.MATCH_FOUND;
            statusText = $"Match {ticket.MatchID} found, starting server on port {ticket.ServerPort}";
            NetworkService.Disconnect(DisconnectReason.Quit);
            EventBus.Raise<ArenaRequestedEvent>(SceneOf(ticket.MapID));
        }

        private string SceneOf(string mapID)
        {
            return GameTables.TryGetMap(mapID, out MapData map) ? map.sceneName : mapID;
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<HandshakeRejectedEvent>(OnHandshakeRejected);
            EventBus.UnSubscribe<ConnectionLostEvent>(OnConnectionLost);
            EventBus.UnSubscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
            EventBus.UnSubscribe<StoredReplayDownloadedEvent>(OnStoredReplayDownloaded);
            MatchmakerClient.Dispose();
            NetworkService.Dispose();
            ServiceProvider.Instance.ClearAllNonPersistanceServices();
        }
    }
}
