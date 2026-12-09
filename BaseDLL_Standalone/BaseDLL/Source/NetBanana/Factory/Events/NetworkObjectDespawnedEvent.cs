using ianco99.ToolBox.Events;

namespace NetBanana.Factory.Events
{
    public struct NetworkObjectDespawnedEvent : IEvent
    {
        public uint networkID;
        public int typeID;

        public void Assign(params object[] parameters)
        {
            networkID = (uint)parameters[0];
            typeID = (int)parameters[1];
        }

        public void Reset()
        {
            networkID = default(uint);
            typeID = default(int);
        }
    }
}
