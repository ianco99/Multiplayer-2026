using NetBanana.Sync;

namespace NetBanana.Session
{
    public struct SessionPeer
    {
        [Net(0)] public int clientID;
        [Net(1)] public string name;
        [Net(2)] public int role;
        [Net(3)] public bool isConnected;

        public SessionPeer(int clientID, string name, int role, bool isConnected)
        {
            this.clientID = clientID;
            this.name = name;
            this.role = role;
            this.isConnected = isConnected;
        }
    }
}
