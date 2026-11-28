using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct ShotEffectsPlayedEvent : IEvent
    {
        public uint playerNetworkID;
        public int weaponIndex;
        public float hitDistance;

        public void Assign(params object[] parameters)
        {
            playerNetworkID = (uint)parameters[0];
            weaponIndex = (int)parameters[1];
            hitDistance = (float)parameters[2];
        }

        public void Reset()
        {
            playerNetworkID = default(uint);
            weaponIndex = default(int);
            hitDistance = default(float);
        }
    }
}
