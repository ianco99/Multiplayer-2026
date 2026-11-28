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
        private readonly NetworkAuthorityMode requestedGameAuthority;
        private readonly TransportKind requestedGameTransport;

        public TransportKind Transport => transport;
        public string Address => address;
        public int Port => port;
        public string PlayerName => playerName;
        public NetworkAuthorityMode Authority => authority;
        public HandshakePurpose Purpose => purpose;
        public int MatchID => matchID;
        public NetworkAuthorityMode RequestedGameAuthority => requestedGameAuthority;
        public TransportKind RequestedGameTransport => requestedGameTransport;

        public NetworkStartSettings(TransportKind transport, string address, int port, string playerName, NetworkAuthorityMode authority,
            HandshakePurpose purpose, int matchID, NetworkAuthorityMode requestedGameAuthority, TransportKind requestedGameTransport)
        {
            this.transport = transport;
            this.address = address;
            this.port = port;
            this.playerName = playerName;
            this.authority = authority;
            this.purpose = purpose;
            this.matchID = matchID;
            this.requestedGameAuthority = requestedGameAuthority;
            this.requestedGameTransport = requestedGameTransport;
        }

        public static NetworkStartSettings ForServer(TransportKind transport, int port, NetworkAuthorityMode authority)
        {
            return new NetworkStartSettings(transport, string.Empty, port, string.Empty, authority, HandshakePurpose.Play, 0, authority, transport);
        }

        public static NetworkStartSettings ForGameServer(TransportKind transport, string address, int port, string playerName,
            NetworkAuthorityMode authority, HandshakePurpose purpose, int matchID)
        {
            return new NetworkStartSettings(transport, address, port, playerName, authority, purpose, matchID, authority, transport);
        }

        public static NetworkStartSettings ForMatchmaker(TransportKind transport, string address, int port, string playerName,
            NetworkAuthorityMode gameAuthority, TransportKind gameTransport, HandshakePurpose purpose)
        {
            return new NetworkStartSettings(transport, address, port, playerName, NetworkAuthorityMode.ServerAuthoritative,
                purpose, 0, gameAuthority, gameTransport);
        }
    }
}
