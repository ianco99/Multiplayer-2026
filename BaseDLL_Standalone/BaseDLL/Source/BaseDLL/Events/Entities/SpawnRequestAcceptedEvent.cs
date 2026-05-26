using ianco99.ToolBox.Events;
using System.Numerics;

namespace NetBanana.Entities
{
    internal struct SpawnRequestAcceptedEvent<NetworkEntityType> : IEvent
    {
        public int networkEntityToSpawn;
        public Vector3 spawnPosition;

        public void Assign(params object[] parameters)
        {
            networkEntityToSpawn = (int)parameters[0];
            spawnPosition = (Vector3)parameters[1];
        }

        public void Reset()
        {
            networkEntityToSpawn = default(int);
            spawnPosition = default(Vector3);
        }
    }

    public struct SpawnRequestAcceptedEvent : IEvent
    {
        public int networkEntityToSpawn;
        public Vector3 spawnPosition;

        public void Assign(params object[] parameters)
        {
            networkEntityToSpawn = (int)parameters[0];
            spawnPosition = (Vector3)parameters[1];
        }

        public void Reset()
        {
            networkEntityToSpawn = default(int);
            spawnPosition = default(Vector3);
        }
    }
}
