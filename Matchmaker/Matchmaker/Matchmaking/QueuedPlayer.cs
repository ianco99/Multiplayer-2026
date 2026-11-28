using NetBanana;
using NetBanana.Transport;

namespace Matchmaker.Matchmaking
{
    internal readonly struct QueuedPlayer
    {
        private readonly int clientID;
        private readonly string name;
        private readonly NetworkAuthorityMode authority;
        private readonly TransportKind transport;

        public int ClientID => clientID;
        public string Name => name;
        public NetworkAuthorityMode Authority => authority;
        public TransportKind Transport => transport;

        public QueuedPlayer(int clientID, string name, NetworkAuthorityMode authority, TransportKind transport)
        {
            this.clientID = clientID;
            this.name = name;
            this.authority = authority;
            this.transport = transport;
        }
    }
}
