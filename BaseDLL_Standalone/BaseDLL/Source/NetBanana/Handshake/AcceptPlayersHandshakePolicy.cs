using NetBanana.Connections;

namespace NetBanana.Handshake
{
    internal sealed class AcceptPlayersHandshakePolicy : IHandshakePolicy
    {
        public HandshakeDecision Evaluate(HandshakeRequest request)
        {
            if (request.Purpose == HandshakePurpose.Spectate)
                return HandshakeDecision.Accept(PeerRole.Spectator);

            return HandshakeDecision.Accept(PeerRole.Player);
        }
    }
}
