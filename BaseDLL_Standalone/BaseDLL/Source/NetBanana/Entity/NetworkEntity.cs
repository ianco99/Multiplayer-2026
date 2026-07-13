using ianco99.ToolBox.Services;
using NetBanana.Reflection;
using System.Numerics;

namespace NetBanana.Entities
{
    internal class NetworkEntity
    {
        public const uint UNASSIGNED_ENTITY_ID = 0;

        public uint ID;
        public int OwnerClientId;

        public Vector3 position;
        public Quaternion rotation;

        public NetworkEntity()
        {

        }

        public NetworkEntity(uint id, int ownerClientId, Vector3 position, Quaternion rotation)
        {
            ID = id;
            OwnerClientId = ownerClientId;
            this.position = position;
            this.rotation = rotation;
        }
    }
}
