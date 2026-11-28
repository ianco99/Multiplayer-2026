using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Authority;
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
        private const float QUEUE_OBSERVATION_SECONDS = 8f;
        private const float STEP_TIMEOUT_SECONDS = 10f;
        private const float LONG_TIMEOUT_SECONDS = 30f;
        private const float MOVE_OBSERVATION_SECONDS = 1f;
        private const float OWNER_SPEED = 2f;
        private const int REQUESTED_COLOR_BASIC = 5;
        private const int REQUESTED_COLOR_RELAY = 7;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        private NetworkAuthority NetworkAuthority => ServiceProvider.Instance.GetService<NetworkAuthority>();
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private ReplayRecorder ReplayRecorder => ServiceProvider.Instance.GetService<ReplayRecorder>();
        private MatchmakerClient MatchmakerClient => ServiceProvider.Instance.GetService<MatchmakerClient>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private readonly List<string> announcements;
        private readonly List<string> chatMessages;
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

            if (arguments.Suite == BANNED_NAME_SUITE || arguments.Suite == DUPLICATE_NAME_SUITE)
            {
                HandshakeRejectReason expectedReason = arguments.Suite == BANNED_NAME_SUITE ? HandshakeRejectReason.Banned : HandshakeRejectReason.NameTaken;
                RunRejectedByMatchmaker(authority, expectedReason);
                return;
            }

            if (arguments.IsViaMatchmaker && !TryFindMatch(authority, out serverAddress, out serverPort, out transport))
                return;

            using (node = new SyncLabNode($"[{arguments.Name}]"))
            {
                EventBus.Subscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.Subscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.Subscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.Subscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
                EventBus.Subscribe<ConnectionLostEvent>(OnConnectionLost);

                NetworkService.StartClient(NetworkStartSettings.ForGameServer(transport, serverAddress, serverPort, arguments.Name, authority, HandshakePurpose.Play, 0));

                bool isConnected = WaitUntil(() => isHandshakeAccepted, STEP_TIMEOUT_SECONDS);
                report.Check(arguments.Suite, "handshake accepted", isConnected, "no handshake acknowledge");

                if (isConnected)
                    RunSuite();

                EventBus.UnSubscribe<HandshakeAcceptedEvent>(OnHandshakeAccepted);
                EventBus.UnSubscribe<LabAnnouncedEvent>(OnLabAnnounced);
                EventBus.UnSubscribe<ChatMessagePublishedEvent>(OnChatMessagePublished);
                EventBus.UnSubscribe<DisconnectedByServerEvent>(OnDisconnectedByServer);
                EventBus.UnSubscribe<ConnectionLostEvent>(OnConnectionLost);
            }
        }

        private bool TryFindMatch(NetworkAuthorityMode authority, out string serverAddress, out int serverPort, out TransportKind serverTransport)
        {
            string suite = arguments.Suite;
            TransportKind gameTransport = ServerLaunchArguments.ParseTransport(arguments.GameTransport);
            serverAddress = arguments.Address;
            serverPort = 0;
            serverTransport = gameTransport;
            bool isMatchFound;

            using (node = new SyncLabNode($"[{arguments.Name} matchmaking]"))
            {
                ConnectToMatchmaker(authority);

                bool hasTicket = WaitUntil(() => MatchmakerClient.HasTicket, STEP_TIMEOUT_SECONDS);
                report.Check(suite, "matchmaker admitted me and created my ticket", hasTicket, "no ticket");

                isMatchFound = hasTicket && WaitUntil(() => MatchmakerClient.Status == TicketStatuses.MATCH_FOUND || MatchmakerClient.Status == TicketStatuses.REJECTED, LONG_TIMEOUT_SECONDS)
                    && MatchmakerClient.Status == TicketStatuses.MATCH_FOUND;
                string ticketMessage = hasTicket ? MatchmakerClient.Ticket.Message : string.Empty;
                report.Check(suite, "matchmaker paired me and launched a server", isMatchFound, $"status {MatchmakerClient.Status} '{ticketMessage}'");

                if (isMatchFound)
                {
                    MatchmakerTicket ticket = MatchmakerClient.Ticket;
                    serverPort = ticket.ServerPort;
                    serverTransport = (TransportKind)ticket.ServerTransport;

                    if (ticket.ServerAddress.Length > 0)
                        serverAddress = ticket.ServerAddress;

                    report.Check(suite, "ticket carries my authority and transport", ticket.Authority == authority && serverTransport == gameTransport,
                        $"authority {ticket.Authority}, transport {serverTransport}");
                    Console.WriteLine($"[{arguments.Name}] match {ticket.MatchID} on {serverAddress}:{serverPort} ({serverTransport}), map {ticket.MapID}");
                }

                NetworkService.Disconnect(DisconnectReason.Quit);
            }

            return isMatchFound;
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

        private void ConnectToMatchmaker(NetworkAuthorityMode authority)
        {
            TransportKind gameTransport = ServerLaunchArguments.ParseTransport(arguments.GameTransport);
            TransportKind matchmakerTransport = ServerLaunchArguments.ParseTransport(arguments.Transport);
            MatchmakerClient.Connect(NetworkStartSettings.ForMatchmaker(matchmakerTransport, arguments.Address, arguments.Port, arguments.Name,
                authority, gameTransport, HandshakePurpose.Play));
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
