using NetBanana.Handshake;
using NetBanana.Transport;

namespace NetBanana
{
    public readonly struct NetworkStartSettings
    {
        private readonly TransportKind transport;
        private readonly string address;
        private readonly int port;
        private readonly string playerName;
        private readonly NetworkAuthorityMode authority;
        private readonly HandshakePurpose purpose;
        private readonly int matchID;
        private readonly TransportKind requestedGameTransport;

        public TransportKind Transport => transport;
        public string Address => address;
        public int Port => port;
        public string PlayerName => playerName;
        public NetworkAuthorityMode Authority => authority;
        public HandshakePurpose Purpose => purpose;
        public int MatchID => matchID;
        public TransportKind RequestedGameTransport => requestedGameTransport;

        public NetworkStartSettings(TransportKind transport, string address, int port, string playerName,
            NetworkAuthorityMode authority, HandshakePurpose purpose, int matchID, TransportKind requestedGameTransport)
        {
            this.transport = transport;
            this.address = address;
            this.port = port;
            this.playerName = playerName;
            this.authority = authority;
            this.purpose = purpose;
            this.matchID = matchID;
            this.requestedGameTransport = requestedGameTransport;
        }

        public static NetworkStartSettings ForServer(TransportKind transport, int port, NetworkAuthorityMode authority)
        {
            return new NetworkStartSettings(transport, string.Empty, port, string.Empty, authority, HandshakePurpose.Play, 0, transport);
        }
    }
}
