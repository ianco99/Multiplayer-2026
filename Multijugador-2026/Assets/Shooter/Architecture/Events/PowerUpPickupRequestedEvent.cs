using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct PowerUpPickupRequestedEvent : IEvent
    {
        public uint powerUpNetworkID;
        public uint pickerNetworkID;
        public int invokingClientID;
        public int seenActivationCount;

        public void Assign(params object[] parameters)
        {
            powerUpNetworkID = (uint)parameters[0];
            pickerNetworkID = (uint)parameters[1];
            invokingClientID = (int)parameters[2];
            seenActivationCount = (int)parameters[3];
        }

        public void Reset()
        {
            powerUpNetworkID = default(uint);
            pickerNetworkID = default(uint);
            invokingClientID = default(int);
            seenActivationCount = default(int);
        }
    }
}
