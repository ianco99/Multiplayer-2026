using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct ShotFiredEvent : IEvent
    {
        public uint shooterNetworkID;
        public int weaponIndex;

        public void Assign(params object[] parameters)
        {
            shooterNetworkID = (uint)parameters[0];
            weaponIndex = (int)parameters[1];
        }

        public void Reset()
        {
            shooterNetworkID = default(uint);
            weaponIndex = default(int);
        }
    }
}
