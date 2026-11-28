using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Matchmaker.Servers;
using NetBanana;
using NetBanana.Connections.Events;
using NetBanana.Handshake;
using NetBanana.Logs;
using NetBanana.Matchmaking;
using NetBanana.Matchmaking.Events;
using NetBanana.Transport;

namespace Matchmaker.Matchmaking
{
    internal sealed class MatchmakingController : IDisposable
    {
        private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        private TicketRegistry TicketRegistry => ServiceProvider.Instance.GetService<TicketRegistry>();
        private MatchQueue MatchQueue => ServiceProvider.Instance.GetService<MatchQueue>();
        private MatchLauncher MatchLauncher => ServiceProvider.Instance.GetService<MatchLauncher>();

        private readonly string publicAddress;
        private readonly List<QueuedPlayer> matchedPlayers;
        private readonly List<QueuedPlayer> queuedPlayers;
        private readonly List<string> matchedNames;
        private readonly List<RunningMatchInfo> runningMatchInfos;

        public MatchmakingController(string publicAddress)
        {
            this.publicAddress = publicAddress;
            matchedPlayers = new List<QueuedPlayer>();
            queuedPlayers = new List<QueuedPlayer>();
            matchedNames = new List<string>();
            runningMatchInfos = new List<RunningMatchInfo>();

            EventBus.Subscribe<PeerAdmittedEvent>(OnPeerAdmitted);
            EventBus.Subscribe<PeerDisconnectedEvent>(OnPeerDisconnected);
            EventBus.Subscribe<RunningMatchesRequestedEvent>(OnRunningMatchesRequested);
            EventBus.Subscribe<SpectateRequestedEvent>(OnSpectateRequested);
        }

        public void Tick()
        {
            while (MatchQueue.TryTakeMatch(matchedPlayers))
            {
                StartMatch(matchedPlayers);
            }
        }

        private void OnPeerAdmitted(in PeerAdmittedEvent peerAdmittedEvent)
        {
            int clientID = peerAdmittedEvent.clientID;
            MatchmakerTicket ticket = TicketRegistry.Create(peerAdmittedEvent.connectionID, clientID, peerAdmittedEvent.name);
            HandshakePurpose purpose = (HandshakePurpose)peerAdmittedEvent.purpose;
            TransportKind gameTransport = (TransportKind)ticket.Transport;

            if (purpose == HandshakePurpose.Play)
            {
                MatchQueue.Enqueue(new QueuedPlayer(clientID, peerAdmittedEvent.name, ticket.Authority, gameTransport));
                NetBananaConsole.Log($"{peerAdmittedEvent.name} queued for {ticket.Authority} over {gameTransport}");
                RefreshQueuedCounts(ticket.Authority, gameTransport);
                return;
            }

            if (purpose == HandshakePurpose.Reconnect)
            {
                if (!MatchLauncher.TryFindMatchOfPlayer(peerAdmittedEvent.name, out RunningMatch match))
                {
                    ticket.SetRejected($"{peerAdmittedEvent.name} has no running match");
                    return;
                }

                NetBananaConsole.Log($"{peerAdmittedEvent.name} sent back to match {match.MatchID} to reconnect");
                SendToMatch(ticket, match, HandshakePurpose.Reconnect);
                return;
            }

            NetBananaConsole.Log($"{peerAdmittedEvent.name} connected to {purpose}");
        }

        private void OnPeerDisconnected(in PeerDisconnectedEvent peerDisconnectedEvent)
        {
            TicketRegistry.ForgetConnection(peerDisconnectedEvent.connectionID);

            if (!peerDisconnectedEvent.wasAdmitted)
                return;

            int clientID = peerDisconnectedEvent.clientID;

            if (TicketRegistry.TryGet(clientID, out MatchmakerTicket ticket) && MatchQueue.Remove(clientID))
            {
                if (TicketRegistry.TryGetName(clientID, out string clientName))
                    NetBananaConsole.Log($"{clientName} left the queue");

                TicketRegistry.Remove(clientID);
                RefreshQueuedCounts(ticket.Authority, (TransportKind)ticket.Transport);
                return;
            }

            TicketRegistry.Remove(clientID);
        }

        private void OnRunningMatchesRequested(in RunningMatchesRequestedEvent runningMatchesRequestedEvent)
        {
            if (!TicketRegistry.TryGet(runningMatchesRequestedEvent.clientID, out MatchmakerTicket ticket))
                return;

            MatchLauncher.CollectRunningMatches(ticket.Authority, runningMatchInfos);
            ticket.SetRunningMatches(runningMatchInfos);
        }

        private void OnSpectateRequested(in SpectateRequestedEvent spectateRequestedEvent)
        {
            if (!TicketRegistry.TryGet(spectateRequestedEvent.clientID, out MatchmakerTicket ticket))
                return;

            if (ticket.Purpose != (int)HandshakePurpose.Spectate)
            {
                ticket.SetRejected("Connect with the Spectate option to watch a match");
                return;
            }

            if (!MatchLauncher.TryGetMatch(spectateRequestedEvent.matchID, out RunningMatch match) || match.Authority != ticket.Authority)
            {
                ticket.SetRejected($"Match {spectateRequestedEvent.matchID} is not running");
                return;
            }

            SendToMatch(ticket, match, HandshakePurpose.Spectate);
        }

        private void StartMatch(List<QueuedPlayer> players)
        {
            matchedNames.Clear();

            for (int i = 0; i < players.Count; i++)
            {
                matchedNames.Add(players[i].Name);
            }

            QueuedPlayer firstPlayer = players[0];
            bool isLaunched = MatchLauncher.TryLaunch(firstPlayer.Authority, firstPlayer.Transport, matchedNames, out RunningMatch match);

            for (int i = 0; i < players.Count; i++)
            {
                if (!TicketRegistry.TryGet(players[i].ClientID, out MatchmakerTicket ticket))
                    continue;

                if (isLaunched)
                    SendToMatch(ticket, match, HandshakePurpose.Play);
                else
                    ticket.SetRejected("The matchmaker could not start a server");
            }
        }

        private void SendToMatch(MatchmakerTicket ticket, RunningMatch match, HandshakePurpose purpose)
        {
            ticket.SetMatchFound(publicAddress, match.Port, (int)match.Transport, match.MatchID, match.MapID, (int)purpose);
        }

        private void RefreshQueuedCounts(NetworkAuthorityMode authority, TransportKind transport)
        {
            MatchQueue.CollectPlayersOf(authority, transport, queuedPlayers);

            for (int i = 0; i < queuedPlayers.Count; i++)
            {
                if (TicketRegistry.TryGet(queuedPlayers[i].ClientID, out MatchmakerTicket ticket))
                    ticket.SetQueued(queuedPlayers.Count);
            }
        }

        public void Dispose()
        {
            EventBus.UnSubscribe<PeerAdmittedEvent>(OnPeerAdmitted);
            EventBus.UnSubscribe<PeerDisconnectedEvent>(OnPeerDisconnected);
            EventBus.UnSubscribe<RunningMatchesRequestedEvent>(OnRunningMatchesRequested);
            EventBus.UnSubscribe<SpectateRequestedEvent>(OnSpectateRequested);
        }
    }
}
