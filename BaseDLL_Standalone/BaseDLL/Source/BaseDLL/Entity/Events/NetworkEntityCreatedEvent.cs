using ianco99.ToolBox.Events;
using System.Numerics;

namespace NetBanana.Entities
{
    internal struct NetworkEntityCreatedEvent : IEvent
    {
        public int networkEntityTypeId;
        public int networkEntityInstanceId;
        public Vector3 position;
        public Quaternion rotation;

        public void Assign(params object[] parameters)
        {
            networkEntityTypeId = (int)parameters[0];
            networkEntityTypeId = (int)parameters[1];
            position = (Vector3)parameters[2];
            rotation = (Quaternion)parameters[3];
        }

        public void Reset()
        {
            networkEntityTypeId = default(int);
            networkEntityInstanceId = default(int);
            position = default(Vector3);
            rotation = default(Quaternion);
        }
    }
}
