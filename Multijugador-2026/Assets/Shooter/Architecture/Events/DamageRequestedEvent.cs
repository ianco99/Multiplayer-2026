using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct DamageRequestedEvent : IEvent
    {
        public uint victimNetworkID;
        public int amount;
        public int attackerClientID;
        public int invokingClientID;

        public void Assign(params object[] parameters)
        {
            victimNetworkID = (uint)parameters[0];
            amount = (int)parameters[1];
            attackerClientID = (int)parameters[2];
            invokingClientID = (int)parameters[3];
        }

        public void Reset()
        {
            victimNetworkID = default(uint);
            amount = default(int);
            attackerClientID = default(int);
            invokingClientID = default(int);
        }
    }
}
