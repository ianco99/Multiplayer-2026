using ianco99.ToolBox.Events;

namespace NetBanana.Events
{
    public struct ObjectSpawnedEvent : IEvent
    {
        public INetworkObject SpawnedObject;

        public void Assign(params object[] parameters)
        {
            SpawnedObject = (INetworkObject)parameters[0];
        }

        public void Reset()
        {
            SpawnedObject = null;
        }
    }
}
