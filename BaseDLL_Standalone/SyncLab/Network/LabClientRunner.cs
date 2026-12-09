using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
using NetBanana.Chat;
using NetBanana.Chat.Events;
using NetBanana.Disconnects;
using NetBanana.Disconnects.Events;
using NetBanana.Factory;
using NetBanana.Factory.Events;
using NetBanana.Handshake;
using NetBanana.Handshake.Events;
using NetBanana.Matchmaking;
using NetBanana.Ping.Events;
using NetBanana.Replay;
using NetBanana.Session;
using NetBanana.Transport;
using SyncLab.Models;
using SyncLab.Models.Events;

namespace SyncLab.Network
{
    public sealed class LabClientRunner
    {
        private const string NET_BASIC_SUITE = "net-basic";
        private const string RELAY_OWNER_SUITE = "relay-owner";
        private const string RELAY_OBSERVER_SUITE = "relay-observer";
        private const string TIMEOUT_SUITE = "timeout-client";
        private const string STAYS_QUEUED_SUITE = "mm-queued";
        private const string BANNED_NAME_SUITE = "mm-banned";
        private const string DUPLICATE_NAME_SUITE = "mm-duplicate";
        private const string RESTORE_HOLDER_SUITE = "restore-holder";
        private const string STORED_REPLAYS_SUITE = "mm-replays";
        private const string RESTORE_DROPPER_SUITE = "restore-dropper";
        private const string RESTORE_RETURNER_SUITE = "restore-returner";
        private const string HOLDER_LABEL = "holder cube";
        private const string DROPPER_LABEL = "dropper cube";
        private const float RESTORE_WAIT_SECONDS = 60f;
        private const float AFTER_RESUME_SECONDS = 3f;
        private const float QUEUE_OBSERVATION_SECONDS = 8f;
        private const float STEP_TIMEOUT_SECONDS = 10f;
        private const float LONG_TIMEOUT_SECONDS = 30f;
        private const float MOVE_OBSERVATION_SECONDS = 1f;
        private const float OWNER_SPEED = 2f;
        private const int REQUESTED_COLOR_BASIC = 5;
        private const int REQUESTED_COLOR_RELAY = 7;
        private const int LAB_FILE_BYTES = 1000;
        private const string LAB_FILE_NAME = "lab.bin";

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthorityRegistry NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthorityRegistry>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();
        private MatchmakerClient MatchmakerClient => ServiceProvider.Instance.GetService<MatchmakerClient>();
        private ChatFileUploader ChatFileUploader => ServiceProvider.Instance.GetService<ChatFileUploader>();
        private ChatFileStore ChatFileStore => ServiceProvider.Instance.GetService<ChatFileStore>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private readonly List<string> announcements;
        private readonly List<string> chatMessages;
        private readonly List<string> publishedFileNames = new List<string>();
        private int publishedFileSender;
        private int publishedFileTransfer;
        private readonly List<LabCubeModel> cubes;
        private SyncLabNode node;
        private bool isHandshakeAccepted;
        private bool isConnectionLost;
        private int disconnectReason;
        private bool wasDisconnectedByServer;
        private bool isHandshakeRejected;
        private int handshakeRejectReason;
        private string handshakeRejectText;

        public LabClientRunner(SyncLabArguments arguments, SyncLabReport report)
        {
            this.arguments = arguments;
            this.report = report;
            announcements = new List<string>();
            chatMessages = new List<string>();
            cubes = new List<LabCubeModel>();
        }

        public void Run()
        {
            NetworkAuthorityMode authority = arguments.Authority == "client" ? NetworkAuthorityMode.ClientAuthoritative : NetworkAuthorityMode.ServerAuthoritative;
            TransportKind transport = ServerLaunchArguments.ParseTransport(arguments.Transport);
            string serverAddress = arguments.Address;
            int serverPort = arguments.Port;

            if (arguments.Suite == STAYS_QUEUED_SUITE)
            {
                RunStaysQueued(authority);
                return;
            }

            if (arguments.Suite == STORED_REPLAYS_SUITE)
            {
                RunStoredReplays(authority);
                return;
            }

            if (arguments.Suite == BANNED_NAME_SUITE || arguments.Suite == DUPLICATE_NAME_SUITE)
            {
                HandshakeRejectReason expectedReason = arguments.Suite == BANNED_NAME_SUITE ? HandshakeRejectReason.Banned : HandshakeRejectReason.NameTaken;
                RunRejectedByMatchmaker(authority, expectedReason);
                return;
            }

            HandshakePurpose purpose = arguments.Suite == RESTORE_RETURNER_SUITE ? HandshakePurpose.Reconnect : HandshakePurpose.Play;
            int matchID = 0;

            if (arguments.IsViaMatchmaker && !new LabMatchmaking(arguments, report).TryFindMatch(authority, purpose, out serverAddress, out serverPort, out transport, out matchID))
                return;

            using (node = new SyncLabNode($"[{arguments.Name}]"))
            {
                EventBus.Subscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.Subscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.Subscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.Subscribe<ChatFilePublishedEvent>(OnChatFilePublished);
                EventBus.Subscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
                EventBus.Subscribe<ConnectionLostEvent>(OnConnectionLost);

                NetworkService.StartClient(NetworkStartSettings.ForGameServer(transport, serverAddress, serverPort, arguments.Name, authority, purpose, matchID));

                bool isConnected = WaitUntil(() => isHandshakeAccepted, STEP_TIMEOUT_SECONDS);
                report.Check(arguments.Suite, "handshake accepted", isConnected, "no handshake acknowledge");

                if (isConnected)
                    RunSuite();

                EventBus.UnSubscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.UnSubscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.UnSubscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.UnSubscribe<ChatFilePublishedEvent>(OnChatFilePublished);
                EventBus.UnSubscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
                EventBus.UnSubscribe<ConnectionLostEvent>(OnConnectionLost);
            }
        }

        private void RunStaysQueued(NetworkAuthorityMode authority)
        {
            using (node = new SyncLabNode($"[{arguments.Name} matchmaking]"))
            {
                ConnectToMatchmaker(authority);
                bool hasTicket = WaitUntil(() => MatchmakerClient.HasTicket, STEP_TIMEOUT_SECONDS);
                Wait(QUEUE_OBSERVATION_SECONDS);
                report.Check(arguments.Suite, $"still queued after {QUEUE_OBSERVATION_SECONDS} s (never paired with another authority or transport)",
                    hasTicket && MatchmakerClient.Status == TicketStatuses.QUEUED, $"status {MatchmakerClient.Status}");
                NetworkService.Disconnect(DisconnectReason.Quit);
            }
        }

        private void RunRejectedByMatchmaker(NetworkAuthorityMode authority, HandshakeRejectReason expectedReason)
        {
            using (node = new SyncLabNode($"[{arguments.Name} matchmaking]"))
            {
                EventBus.Subscribe<HandshakeRejectedEvent>(OnHandshakeRejected);
                ConnectToMatchmaker(authority);
                bool isRejected = WaitUntil(() => isHandshakeRejected, STEP_TIMEOUT_SECONDS);
                report.Check(arguments.Suite, $"matchmaker rejected the handshake with reason {expectedReason}",
                    isRejected && handshakeRejectReason == (int)expectedReason, $"rejected {isRejected}, reason {(HandshakeRejectReason)handshakeRejectReason}, '{handshakeRejectText}'");
                report.Check(arguments.Suite, "no ticket was created", !MatchmakerClient.HasTicket, "ticket exists");
                EventBus.UnSubscribe<HandshakeRejectedEvent>(OnHandshakeRejected);
            }
        }

        private void RunStoredReplays(NetworkAuthorityMode authority)
        {
            string suite = arguments.Suite;

            using (node = new SyncLabNode($"[{arguments.Name} replays]"))
            {
                ConnectToMatchmaker(authority, HandshakePurpose.BrowseReplays);

                if (!WaitUntil(() => MatchmakerClient.HasTicket, STEP_TIMEOUT_SECONDS))
                {
                    report.Check(suite, "matchmaker admitted me to browse replays", false, "no ticket");
                    return;
                }

                MatchmakerTicket ticket = MatchmakerClient.Ticket;
                ticket.RequestStoredReplays();
                bool hasList = WaitUntil(() => ticket.StoredReplaysRevision > 0, STEP_TIMEOUT_SECONDS);
                report.Check(suite, "matchmaker listed the replays stored in its database", hasList && ticket.StoredReplays.Count > 0,
                    $"{ticket.StoredReplays.Count} replays, status {ticket.Status} '{ticket.Message}'");

                if (ticket.StoredReplays.Count == 0)
                    return;

                StoredReplayInfo newest = ticket.StoredReplays[ticket.StoredReplays.Count - 1];
                Console.WriteLine($"[{arguments.Name}] downloading replay {newest.replayID}: {newest.playerNames}, {newest.dateText}, {newest.sizeBytes} bytes");
                ticket.RequestStoredReplay(newest.replayID);
                byte[] replayData = null;
                bool isDownloaded = WaitUntil(() => MatchmakerClient.TryGetStoredReplay(newest.replayID, out replayData), LONG_TIMEOUT_SECONDS);
                ReplayFile replayFile = isDownloaded ? ReplayFile.FromBytes(replayData) : null;
                report.Check(suite, "the replay downloaded in chunks over the ticket and parses", replayFile != null && replayData.Length == newest.sizeBytes && replayFile.Records.Count > 0,
                    isDownloaded ? $"{replayData.Length} bytes, {replayFile.Records.Count} records" : "not downloaded");
                NetworkService.Disconnect(DisconnectReason.Quit);
            }
        }

        private void ConnectToMatchmaker(NetworkAuthorityMode authority)
        {
            ConnectToMatchmaker(authority, HandshakePurpose.Play);
        }

        private void ConnectToMatchmaker(NetworkAuthorityMode authority, HandshakePurpose purpose)
        {
            TransportKind gameTransport = ServerLaunchArguments.ParseTransport(arguments.GameTransport);
            TransportKind matchmakerTransport = ServerLaunchArguments.ParseTransport(arguments.Transport);
            MatchmakerClient.Connect(NetworkStartSettings.ForMatchmaker(matchmakerTransport, arguments.Address, arguments.Port, arguments.Name,
                authority, gameTransport, purpose));
        }

        private void RunSuite()
        {
            if (arguments.Suite == NET_BASIC_SUITE)
                RunNetBasic();
            else if (arguments.Suite == RELAY_OWNER_SUITE)
                RunRelayOwner();
            else if (arguments.Suite == RELAY_OBSERVER_SUITE)
                RunRelayObserver();
            else if (arguments.Suite == TIMEOUT_SUITE)
                RunTimeoutClient();
            else if (arguments.Suite == RESTORE_HOLDER_SUITE)
                RunRestoreHolder();
            else if (arguments.Suite == RESTORE_DROPPER_SUITE)
                RunRestoreDropper();
            else if (arguments.Suite == RESTORE_RETURNER_SUITE)
                RunRestoreReturner();
        }

        private void RunNetBasic()
        {
            string suite = arguments.Suite;
            LabCubeModel cube = null;
            bool hasCube = WaitUntil(() => TryFindCube(true, out cube), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "server spawned a cube through the registry (model + factory)", hasCube, "no cube spawned");

            if (!hasCube)
                return;

            bool hasLabel = WaitUntil(() => cube.Label == $"cube for {arguments.Name}", STEP_TIMEOUT_SECONDS);
            report.Check(suite, "encrypted string field arrived", hasLabel, $"label is '{cube.Label}'");

            float firstPosition = cube.PositionX;
            Wait(MOVE_OBSERVATION_SECONDS);
            report.Check(suite, "server-driven Sortable float keeps updating", cube.PositionX > firstPosition, $"{firstPosition} -> {cube.PositionX}");

            report.Check(suite, "client is not the authority of a server-owned cube", !IsAuthority(cube), "client claims authority");
            cube.RequestColor(REQUESTED_COLOR_BASIC);
            report.Check(suite, "request RPC skipped the local body", cube.Color != REQUESTED_COLOR_BASIC, "local body ran on a non-authority");

            bool hasColor = WaitUntil(() => cube.Color == REQUESTED_COLOR_BASIC && cube.History.Count == 1, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "server executed the request and the field synced back", hasColor, $"color {cube.Color}, history {cube.History.Count}");

            bool hasAnnouncement = WaitUntil(() => announcements.Contains($"color {REQUESTED_COLOR_BASIC}"), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "Everyone RPC called inside the request body was mirrored", hasAnnouncement, $"{announcements.Count} announcements");

            NetworkService.Chat.Submit("hello from " + arguments.Name);
            bool hasChat = WaitUntil(() => chatMessages.Contains("hello from " + arguments.Name), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "chat Submit -> server Publish -> mirrored to sender", hasChat, $"{chatMessages.Count} chat lines");

            byte[] labFile = new byte[LAB_FILE_BYTES];
            new Random(arguments.Seed).NextBytes(labFile);
            ChatFileUploader.Upload(LAB_FILE_NAME, labFile);
            bool hasFile = WaitUntil(() => publishedFileNames.Contains(LAB_FILE_NAME), STEP_TIMEOUT_SECONDS);
            bool isSameFile = hasFile && ChatFileStore.TryGetData(publishedFileSender, publishedFileTransfer, out byte[] receivedFile) && AreEqual(labFile, receivedFile);
            report.Check(suite, $"a {LAB_FILE_BYTES}-byte file went through the chat in Base64 chunks and arrived intact", isSameFile, $"published {hasFile}");

            ReplayFile replayFile = ReplayRecorder.CreateFile((int)NetworkAuthority.Mode, (int)TransportKind.Udp, arguments.Name, string.Empty);
            replayFile.Write(arguments.ReplayFilePath);
            report.Check(suite, "replay file written", replayFile.Records.Count > 0, "no records");
            Console.WriteLine($"[{arguments.Name}] replay {arguments.ReplayFilePath}: {replayFile.Records.Count} records, {replayFile.Duration:0.0} s");

            NetworkService.Chat.Submit("this contains a BadWord inside");
            bool isBanned = WaitUntil(() => wasDisconnectedByServer, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "banned term kicks the client with reason Banned", isBanned && disconnectReason == (int)DisconnectReason.Banned, $"disconnected {wasDisconnectedByServer}, reason {disconnectReason}");
            report.Check(suite, "banned message was not published", !chatMessages.Contains("this contains a BadWord inside"), "banned text was published");
        }

        private void RunRelayOwner()
        {
            string suite = arguments.Suite;
            bool isPlaying = WaitUntil(() => NetworkService.Session.IsPlaying, LONG_TIMEOUT_SECONDS);
            report.Check(suite, "session reached Playing with two players", isPlaying, $"phase {NetworkService.Session.Phase}");

            NetworkFactory.RequestSpawn(LabCubeModel.TYPE_ID);
            LabCubeModel cube = null;
            bool hasCube = WaitUntil(() => TryFindCube(true, out cube), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "relay spawned my cube with me as owner", hasCube, "no owned cube");

            if (!hasCube)
                return;

            report.Check(suite, "owner client is the authority of its cube", IsAuthority(cube), "not authority");
            cube.SetLabel("owner cube");

            bool hasColor = WaitUntil(() =>
            {
                cube.Move(OWNER_SPEED * 0.01f);
                return cube.Color == REQUESTED_COLOR_RELAY;
            }, LONG_TIMEOUT_SECONDS);
            report.Check(suite, "observer's request RPC reached me through the relay and ran here", hasColor, $"color {cube.Color}");

            Wait(2f);
        }

        private void RunRelayObserver()
        {
            string suite = arguments.Suite;
            LabCubeModel cube = null;
            bool hasCube = WaitUntil(() => TryFindCube(false, out cube) && cube.Label == "owner cube", LONG_TIMEOUT_SECONDS);
            report.Check(suite, "other client's cube and its fields arrived through the relay", hasCube, "no foreign cube");

            if (!hasCube)
                return;

            float firstPosition = cube.PositionX;
            Wait(MOVE_OBSERVATION_SECONDS);
            report.Check(suite, "owner-driven position keeps updating through the relay", cube.PositionX > firstPosition, $"{firstPosition} -> {cube.PositionX}");

            cube.RequestColor(REQUESTED_COLOR_RELAY);
            bool hasColor = WaitUntil(() => cube.Color == REQUESTED_COLOR_RELAY, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "request executed by the owner and synced back", hasColor, $"color {cube.Color}");

            bool hasAnnouncement = WaitUntil(() => announcements.Contains($"color {REQUESTED_COLOR_RELAY}"), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "owner's Everyone RPC mirrored to me", hasAnnouncement, $"{announcements.Count} announcements");
        }

        private LabCubeModel SpawnOwnCube(string label)
        {
            WaitUntil(() => NetworkService.Session.IsPlaying, LONG_TIMEOUT_SECONDS);
            NetworkFactory.RequestSpawn(LabCubeModel.TYPE_ID);
            LabCubeModel cube = null;
            bool hasCube = WaitUntil(() => TryFindCube(true, out cube), STEP_TIMEOUT_SECONDS);
            report.Check(arguments.Suite, "relay spawned my cube", hasCube, "no owned cube");

            if (hasCube)
                cube.SetLabel(label);

            return cube;
        }

        private void RunRestoreHolder()
        {
            string suite = arguments.Suite;
            LabCubeModel cube = SpawnOwnCube(HOLDER_LABEL);

            if (cube == null)
                return;

            bool hasSeenPause = false;
            bool hasSeenResume = false;
            float secondsSinceResume = 0f;
            float elapsed = 0f;

            while (elapsed < RESTORE_WAIT_SECONDS && NetworkService.IsRunning && secondsSinceResume < AFTER_RESUME_SECONDS)
            {
                if (IsAuthority(cube))
                    cube.Move(OWNER_SPEED * 0.01f);

                float stepSeconds = node.Step();
                elapsed += stepSeconds;
                int phase = NetworkService.Session.Phase;
                hasSeenResume |= hasSeenPause && phase == SessionPhases.PLAYING;
                hasSeenPause |= phase == SessionPhases.PAUSED;

                if (hasSeenResume)
                    secondsSinceResume += stepSeconds;
            }

            report.Check(suite, "relay paused the match when the other client dropped", hasSeenPause, $"phase {NetworkService.Session.Phase}");
            report.Check(suite, "match resumed after the state was restored", hasSeenResume, $"phase {NetworkService.Session.Phase}");
        }

        private void RunRestoreDropper()
        {
            LabCubeModel cube = SpawnOwnCube(DROPPER_LABEL);

            while (cube != null && NetworkService.IsRunning)
            {
                cube.Move(OWNER_SPEED * 0.01f);
                node.Step();
            }
        }

        private void RunRestoreReturner()
        {
            string suite = arguments.Suite;
            bool isPlaying = WaitUntil(() => NetworkService.Session.IsPlaying, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "match is playing again after the restore", isPlaying, $"phase {NetworkService.Session.Phase}");

            LabCubeModel myCube = null;
            bool hasMyCube = WaitUntil(() => TryFindCube(true, out myCube) && myCube.Label == DROPPER_LABEL, STEP_TIMEOUT_SECONDS);
            report.Check(suite, "my cube came back from the other client with its label", hasMyCube, myCube == null ? "no owned cube" : $"label '{myCube.Label}'");

            if (!hasMyCube)
                return;

            report.Check(suite, "my cube kept the position it had before I dropped", myCube.PositionX > 0f, $"position {myCube.PositionX}");
            bool isMyAuthorityAgain = WaitUntil(() => IsAuthority(myCube), STEP_TIMEOUT_SECONDS);
            report.Check(suite, "I am the authority of my cube again", isMyAuthorityAgain, "still restoring");

            NetworkFactory.CollectModels(cubes);
            bool hasHolderCube = false;

            for (int i = 0; i < cubes.Count; i++)
            {
                hasHolderCube |= cubes[i].Label == HOLDER_LABEL;
            }

            report.Check(suite, "the other client's cube arrived too", hasHolderCube, $"{cubes.Count} cubes");
            WaitUntil(() => false, AFTER_RESUME_SECONDS);
        }

        private void RunTimeoutClient()
        {
            bool isLost = WaitUntil(() => isConnectionLost || wasDisconnectedByServer, LONG_TIMEOUT_SECONDS);
            report.Check(arguments.Suite, "client disconnects when the server stops pinging", isLost && isConnectionLost, $"lost {isConnectionLost}, notified {wasDisconnectedByServer}");
        }

        private bool TryFindCube(bool mustBeOwned, out LabCubeModel cube)
        {
            NetworkFactory.CollectModels(cubes);

            for (int i = 0; i < cubes.Count; i++)
            {
                if (!NetworkFactory.TryGetNetworkID(cubes[i], out uint networkID) || !NetworkFactory.TryGetRecord(networkID, out NetworkRecord record))
                    continue;

                bool isOwned = record.ownerClientID == NetworkAuthority.LocalClientID;

                if (isOwned == mustBeOwned || !mustBeOwned)
                {
                    cube = cubes[i];
                    return true;
                }
            }

            cube = null;
            return false;
        }

        private bool IsAuthority(LabCubeModel cube)
        {
            return NetworkFactory.TryGetNetworkID(cube, out uint networkID) && NetworkAuthority.IsLocalAuthority(networkID);
        }

        private bool WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            float elapsed = 0f;

            while (elapsed < timeoutSeconds)
            {
                if (condition())
                    return true;

                elapsed += node.Step();
            }

            return condition();
        }

        private void Wait(float seconds)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += node.Step();
            }
        }

        private void OnHandshakeAccepted(in HandshakeAcceptedEvent handshakeAcceptedEvent)
        {
            isHandshakeAccepted = true;
        }

        private void OnHandshakeRejected(in HandshakeRejectedEvent handshakeRejectedEvent)
        {
            isHandshakeRejected = true;
            handshakeRejectReason = handshakeRejectedEvent.reason;
            handshakeRejectText = handshakeRejectedEvent.text;
        }

        private void OnLabAnnounced(in LabAnnouncedEvent labAnnouncedEvent)
        {
            announcements.Add(labAnnouncedEvent.text);
        }

        private static bool AreEqual(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
                return false;

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i])
                    return false;
            }

            return true;
        }

        private void OnChatFilePublished(in ChatFilePublishedEvent chatFilePublishedEvent)
        {
            publishedFileNames.Add(chatFilePublishedEvent.fileName);
            publishedFileSender = chatFilePublishedEvent.senderClientID;
            publishedFileTransfer = chatFilePublishedEvent.transferID;
        }

        private void OnChatMessagePublished(in ChatMessagePublishedEvent chatMessagePublishedEvent)
        {
            chatMessages.Add(chatMessagePublishedEvent.text);
        }

        private void OnDisconnectedByServer(in DisconnectedByServerEvent disconnectedByServerEvent)
        {
            wasDisconnectedByServer = true;
            disconnectReason = disconnectedByServerEvent.reason;
        }

        private void OnConnectionLost(in ConnectionLostEvent connectionLostEvent)
        {
            isConnectionLost = true;
        }
    }
}
