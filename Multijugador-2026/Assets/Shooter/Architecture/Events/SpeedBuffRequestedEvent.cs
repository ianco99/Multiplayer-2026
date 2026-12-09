using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct SpeedBuffRequestedEvent : IEvent
    {
        public uint playerNetworkID;
        public int invokingClientID;

        public void Assign(params object[] parameters)
        {
            playerNetworkID = (uint)parameters[0];
            invokingClientID = (int)parameters[1];
        }

        public void Reset()
        {
            playerNetworkID = default(uint);
            invokingClientID = default(int);
        }
    }
}
