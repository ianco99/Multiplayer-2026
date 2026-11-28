using ianco99.ToolBox.Services;
using NetBanana.Connections;

namespace NetBanana.Authority
{
    public sealed class NetworkAuthority : IService
    {
        public bool IsPersistance => false;

        private bool isServer;
        private NetworkAuthorityMode mode;
        private int localClientID;
        private PeerRole localRole;

        public bool IsServer => isServer;
        public NetworkAuthorityMode Mode => mode;
        public int LocalClientID => localClientID;
        public PeerRole LocalRole => localRole;

        public void Configure(bool isServer, NetworkAuthorityMode mode, int localClientID, PeerRole localRole)
        {
            this.isServer = isServer;
            this.mode = mode;
            this.localClientID = localClientID;
            this.localRole = localRole;
        }
    }
}
