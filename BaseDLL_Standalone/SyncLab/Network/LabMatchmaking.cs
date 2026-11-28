using System;
using ianco99.ToolBox.Services;
using NetBanana;
using NetBanana.Disconnects;
using NetBanana.Handshake;
using NetBanana.Matchmaking;
using NetBanana.Transport;

namespace SyncLab.Network
{
    public sealed class LabMatchmaking
    {
        private const float STEP_TIMEOUT_SECONDS = 10f;
        private const float MATCH_TIMEOUT_SECONDS = 30f;
        private const float MATCH_LIST_RETRY_SECONDS = 1f;

        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private MatchmakerClient MatchmakerClient => ServiceProvider.Instance.GetService<MatchmakerClient>();

        private readonly SyncLabArguments arguments;
        private readonly SyncLabReport report;
        private SyncLabNode node;

        public LabMatchmaking(SyncLabArguments arguments, SyncLabReport report)
        {
            this.arguments = arguments;
            this.report = report;
        }

        public bool TryFindMatch(NetworkAuthorityMode authority, out string serverAddress, out int serverPort, out TransportKind serverTransport)
        {
            return TryFindMatch(authority, HandshakePurpose.Play, out serverAddress, out serverPort, out serverTransport, out int matchID);
        }

        public bool TryFindMatch(NetworkAuthorityMode authority, HandshakePurpose purpose, out string serverAddress, out int serverPort, out TransportKind serverTransport, out int matchID)
        {
            string suite = arguments.Suite;
            TransportKind gameTransport = ServerLaunchArguments.ParseTransport(arguments.GameTransport);
            TransportKind matchmakerTransport = ServerLaunchArguments.ParseTransport(arguments.Transport);
            serverAddress = arguments.Address;
            serverPort = 0;
            serverTransport = gameTransport;
            matchID = 0;
            bool isMatchFound;

            using (node = new SyncLabNode($"[{arguments.Name} matchmaking]"))
            {
                MatchmakerClient.Connect(NetworkStartSettings.ForMatchmaker(matchmakerTransport, arguments.Address, arguments.Port, arguments.Name,
                    authority, gameTransport, purpose));

                bool hasTicket = WaitUntil(() => MatchmakerClient.HasTicket, STEP_TIMEOUT_SECONDS);
                report.Check(suite, "matchmaker admitted me and created my ticket", hasTicket, "no ticket");

                if (hasTicket && purpose == HandshakePurpose.Spectate)
                    RequestFirstRunningMatch();

                isMatchFound = hasTicket && WaitUntil(() => MatchmakerClient.Status == TicketStatuses.MATCH_FOUND || MatchmakerClient.Status == TicketStatuses.REJECTED, MATCH_TIMEOUT_SECONDS)
                    && MatchmakerClient.Status == TicketStatuses.MATCH_FOUND;
                string ticketMessage = hasTicket ? MatchmakerClient.Ticket.Message : string.Empty;
                report.Check(suite, "matchmaker paired me and launched a server", isMatchFound, $"status {MatchmakerClient.Status} '{ticketMessage}'");

                if (isMatchFound)
                {
                    MatchmakerTicket ticket = MatchmakerClient.Ticket;
                    matchID = ticket.MatchID;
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

        private void RequestFirstRunningMatch()
        {
            MatchmakerTicket ticket = MatchmakerClient.Ticket;
            bool hasMatches = WaitUntil(() =>
            {
                if (ticket.RunningMatches.Count > 0)
                    return true;

                ticket.RequestRunningMatches();
                WaitFor(MATCH_LIST_RETRY_SECONDS);
                return ticket.RunningMatches.Count > 0;
            }, MATCH_TIMEOUT_SECONDS);

            report.Check(arguments.Suite, "matchmaker listed the running matches of my authority", hasMatches, $"{ticket.RunningMatches.Count} matches");

            if (!hasMatches)
                return;

            RunningMatchInfo match = ticket.RunningMatches[0];
            Console.WriteLine($"[{arguments.Name}] spectating match {match.matchID}: {match.playerNames} ({(TransportKind)match.transport})");
            ticket.RequestSpectate(match.matchID);
        }

        private void WaitFor(float seconds)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += node.Step();
            }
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
    }
}
