namespace NetBanana.Handshake
{
    public readonly struct HandshakeRequest
    {
        private readonly int connectionID;
        private readonly string clientName;
        private readonly NetworkAuthorityMode authority;
        private readonly int transport;
        private readonly HandshakePurpose purpose;
        private readonly int matchID;

        public int ConnectionID => connectionID;
        public string ClientName => clientName;
        public NetworkAuthorityMode Authority => authority;
        public int Transport => transport;
        public HandshakePurpose Purpose => purpose;
        public int MatchID => matchID;

        public HandshakeRequest(int connectionID, string clientName, NetworkAuthorityMode authority, int transport, HandshakePurpose purpose, int matchID)
        {
            this.connectionID = connectionID;
            this.clientName = clientName;
            this.authority = authority;
            this.transport = transport;
            this.purpose = purpose;
            this.matchID = matchID;
        }
    }
}
