using ianco99.ToolBox.Events;

namespace NetBanana.Factory.Events
{
    public struct NetworkObjectSpawnedEvent : IEvent
    {
        public uint networkID;
        public int typeID;
        public int ownerClientID;

        public void Assign(params object[] parameters)
        {
            networkID = (uint)parameters[0];
            typeID = (int)parameters[1];
            ownerClientID = (int)parameters[2];
        }

        public void Reset()
        {
            networkID = default(uint);
            typeID = default(int);
            ownerClientID = default(int);
        }
    }
}
