using ianco99.ToolBox.Events;

namespace NetBanana.Events
{
    public struct ObjectDespawnedEvent : IEvent
    {
        public int NetworkId;

        public void Assign(params object[] parameters)
        {
            NetworkId = (int)parameters[0];
        }

        public void Reset()
        {
            NetworkId = 0;
        }
    }
}
