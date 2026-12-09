using NetBanana.Sync;

namespace NetBanana.Factory
{
    public struct NetworkRecord
    {
        public const int STATE_SPAWNING = 0;
        public const int STATE_ALIVE = 1;
        public const int STATE_DEAD = 2;

        [Net(0)] public uint networkID;
        [Net(1)] public int typeID;
        [Net(2)] public int ownerClientID;
        [Net(3)] public int state;

        public NetworkRecord(uint networkID, int typeID, int ownerClientID, int state)
        {
            this.networkID = networkID;
            this.typeID = typeID;
            this.ownerClientID = ownerClientID;
            this.state = state;
        }
    }
}
