using NetBanana.Connections;

namespace NetBanana.Handshake
{
    public readonly struct HandshakeDecision
    {
        public const int AUTOMATIC_CLIENT_ID = int.MinValue;

        private readonly bool isAccepted;
        private readonly HandshakeRejectReason rejectReason;
        private readonly int clientID;
        private readonly PeerRole role;
        private readonly string text;

        public bool IsAccepted => isAccepted;
        public HandshakeRejectReason RejectReason => rejectReason;
        public int ClientID => clientID;
        public PeerRole Role => role;
        public string Text => text;

        private HandshakeDecision(bool isAccepted, HandshakeRejectReason rejectReason, int clientID, PeerRole role, string text)
        {
            this.isAccepted = isAccepted;
            this.rejectReason = rejectReason;
            this.clientID = clientID;
            this.role = role;
            this.text = text;
        }

        public static HandshakeDecision Accept(PeerRole role) => new HandshakeDecision(true, HandshakeRejectReason.None, AUTOMATIC_CLIENT_ID, role, string.Empty);
        public static HandshakeDecision AcceptWithClientID(int clientID, PeerRole role) => new HandshakeDecision(true, HandshakeRejectReason.None, clientID, role, string.Empty);
        public static HandshakeDecision Reject(HandshakeRejectReason reason, string text) => new HandshakeDecision(false, reason, Peer.UNASSIGNED_CLIENT_ID, PeerRole.Unknown, text);
    }
}
