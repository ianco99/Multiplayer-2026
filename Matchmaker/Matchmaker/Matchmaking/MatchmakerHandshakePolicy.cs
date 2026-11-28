using ianco99.ToolBox.Services;
using Matchmaker.Servers;
using NetBanana.Chat;
using NetBanana.Connections;
using NetBanana.Handshake;
using NetBanana.Matchmaking;
using NetBanana.Transport;

namespace Matchmaker.Matchmaking
{
    internal sealed class MatchmakerHandshakePolicy : IHandshakePolicy
    {
        private BanRegistry BanRegistry => ServiceProvider.Instance.GetService<BanRegistry>();
        private TicketRegistry TicketRegistry => ServiceProvider.Instance.GetService<TicketRegistry>();
        private MatchQueue MatchQueue => ServiceProvider.Instance.GetService<MatchQueue>();
        private MatchLauncher MatchLauncher => ServiceProvider.Instance.GetService<MatchLauncher>();
        private ServerCatalog ServerCatalog => ServiceProvider.Instance.GetService<ServerCatalog>();

        public HandshakeDecision Evaluate(HandshakeRequest request)
        {
            string clientName = request.ClientName;

            if (string.IsNullOrWhiteSpace(clientName) || clientName.IndexOf(ServerLaunchArguments.PLAYER_NAMES_SEPARATOR) >= 0)
                return HandshakeDecision.Reject(HandshakeRejectReason.InvalidRequest, $"A name is required and cannot contain '{ServerLaunchArguments.PLAYER_NAMES_SEPARATOR}'");

            if (BanRegistry.IsBanned(clientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.Banned, $"{clientName} is banned");

            if (TicketRegistry.HasClientNamed(clientName) || MatchQueue.Contains(clientName))
                return HandshakeDecision.Reject(HandshakeRejectReason.NameTaken, $"{clientName} is already connected to the matchmaker");

            TransportKind gameTransport = (TransportKind)request.Transport;

            if (request.Purpose == HandshakePurpose.Play)
            {
                if (!ServerCatalog.Supports(request.Authority, gameTransport))
                    return HandshakeDecision.Reject(HandshakeRejectReason.InvalidRequest, $"There is no {request.Authority} server over {gameTransport}");

                if (MatchLauncher.TryFindMatchOfPlayer(clientName, out RunningMatch playingMatch))
                    return HandshakeDecision.Reject(HandshakeRejectReason.NameTaken, $"{clientName} is already playing match {playingMatch.MatchID}");
            }

            if (request.Purpose == HandshakePurpose.Reconnect)
            {
                bool hasMatch = MatchLauncher.TryFindMatchOfPlayer(clientName, out RunningMatch reconnectMatch);

                if (!hasMatch || reconnectMatch.Authority != request.Authority)
                    return HandshakeDecision.Reject(HandshakeRejectReason.ReconnectExpired, $"{clientName} has no running {request.Authority} match to rejoin");
            }

            TicketRegistry.RememberRequest(request);
            return HandshakeDecision.Accept(PeerRole.Player);
        }
    }
}
