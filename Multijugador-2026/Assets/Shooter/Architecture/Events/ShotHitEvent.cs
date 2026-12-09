using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct ShotHitEvent : IEvent
    {
        public uint shooterNetworkID;
        public uint victimNetworkID;
        public int damage;

        public void Assign(params object[] parameters)
        {
            shooterNetworkID = (uint)parameters[0];
            victimNetworkID = (uint)parameters[1];
            damage = (int)parameters[2];
        }

        public void Reset()
        {
            shooterNetworkID = default(uint);
            victimNetworkID = default(uint);
            damage = default(int);
        }
    }
}
