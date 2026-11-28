using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct PlayerDiedEvent : IEvent
    {
        public uint victimNetworkID;
        public int killerClientID;

        public void Assign(params object[] parameters)
        {
            victimNetworkID = (uint)parameters[0];
            killerClientID = (int)parameters[1];
        }

        public void Reset()
        {
            victimNetworkID = default(uint);
            killerClientID = default(int);
        }
    }
}
