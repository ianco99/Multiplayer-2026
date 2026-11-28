namespace NetBanana.Handshake
{
    public interface IHandshakePolicy
    {
        HandshakeDecision Evaluate(HandshakeRequest request);
    }
}
