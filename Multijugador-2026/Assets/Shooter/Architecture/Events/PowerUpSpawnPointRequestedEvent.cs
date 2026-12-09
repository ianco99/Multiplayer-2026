using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct PowerUpSpawnPointRequestedEvent : IEvent
    {
        public uint powerUpNetworkID;
        public int attempt;

        public void Assign(params object[] parameters)
        {
            powerUpNetworkID = (uint)parameters[0];
            attempt = (int)parameters[1];
        }

        public void Reset()
        {
            powerUpNetworkID = default(uint);
            attempt = default(int);
        }
    }
}
