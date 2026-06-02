using ianco99.ToolBox.Events;
using System.Numerics;

namespace NetBanana.Entities
{
    internal struct NetworkEntityCreatedEvent : IEvent
    {
        public int networkEntityTypeId;
        public uint networkEntityInstanceId;
        public int networkEntityOwnerId;
        public Vector3 position;
        public Quaternion rotation;

        public void Assign(params object[] parameters)
        {
            networkEntityTypeId = (int)parameters[0];
            networkEntityInstanceId = (uint)parameters[1];
            networkEntityOwnerId = (int)parameters[2];
            position = (Vector3)parameters[3];
            rotation = (Quaternion)parameters[4];
        }

        public void Reset()
        {
            networkEntityTypeId = default(int);
            networkEntityInstanceId = default(uint);
            networkEntityOwnerId = default(int);
            position = default(Vector3);
            rotation = default(Quaternion);
        }
    }
}
