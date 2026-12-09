using System;
using System.Collections.Generic;
using ianco99.ToolBox.Services;
using NetBanana.Chat;
using NetBanana.Connections;
using NetBanana.Handshake;

namespace NetBanana.Session
{
    public sealed class SessionHandshakePolicy : IHandshakePolicy
    {
        private SessionController SessionController => ServiceProvider.Instance.GetService<SessionController>();
        private BanRegistry BanRegistry => ServiceProvider.Instance.GetService<BanRegistry>();

        private readonly NetworkAuthorityMode authority;

        public SessionHandshakePolicy(NetworkAuthorityMode authority)
        {
            this.authority = authority;
        }

        public HandshakeDecision Evaluate(HandshakeRequest request)
        {
            NetworkSession session = SessionController.Session;

            if (string.IsNullOrWhiteSpace(request.ClientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.InvalidRequest, "A player name is required");

            if (BanRegistry.IsBanned(request.ClientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.Banned, $"{request.ClientName} is banned");

            if (request.Authority != authority)
                return HandshakeDecision.Reject(HandshakeRejectReason.InvalidRequest, $"This match runs {authority}");

            if (request.Purpose == HandshakePurpose.Spectate)
                return HandshakeDecision.Accept(PeerRole.Spectator);

            if (request.Purpose == HandshakePurpose.Reconnect)
                return EvaluateReconnect(session, request.ClientName);

            if (!IsExpected(request.ClientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.NotExpected, $"{request.ClientName} is not part of this match");

            if (IsConnectedPlayer(session, request.ClientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.NameTaken, $"{request.ClientName} is already playing");

            if (session.Phase != SessionPhases.WAITING_FOR_PLAYERS)
                return HandshakeDecision.Reject(HandshakeRejectReason.MatchFull, "The match already started");

            return HandshakeDecision.Accept(PeerRole.Player);
        }

        private HandshakeDecision EvaluateReconnect(NetworkSession session, string clientName)
        {
            if (session.Phase != SessionPhases.PAUSED || !session.TryGetPeer(session.PausedForClientID, out SessionPeer pausedPeer))
                return HandshakeDecision.Reject(HandshakeRejectReason.ReconnectExpired, "There is no paused match to rejoin");

            if (!string.Equals(pausedPeer.name, clientName, StringComparison.OrdinalIgnoreCase))
                return HandshakeDecision.Reject(HandshakeRejectReason.ReconnectExpired, $"{clientName} was not the disconnected player");

            return HandshakeDecision.AcceptWithClientID(pausedPeer.clientID, PeerRole.Player);
        }

        private bool IsExpected(string clientName)
        {
            IReadOnlyList<string> expectedNames = SessionController.ExpectedPlayerNames;

            if (expectedNames.Count == 0)
                return true;

            for (int i = 0; i < expectedNames.Count; i++)
            {
                if (string.Equals(expectedNames[i], clientName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool IsConnectedPlayer(NetworkSession session, string clientName)
        {
            IReadOnlyList<SessionPeer> peers = session.Peers;

            for (int i = 0; i < peers.Count; i++)
            {
                if (peers[i].isConnected && peers[i].role == (int)PeerRole.Player && string.Equals(peers[i].name, clientName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
