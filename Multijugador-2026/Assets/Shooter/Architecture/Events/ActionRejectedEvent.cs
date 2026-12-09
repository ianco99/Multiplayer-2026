using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Events
{
    public struct ActionRejectedEvent : IEvent
    {
        public uint playerNetworkID;
        public int rejectionCode;

        public void Assign(params object[] parameters)
        {
            playerNetworkID = (uint)parameters[0];
            rejectionCode = (int)parameters[1];
        }

        public void Reset()
        {
            playerNetworkID = default(uint);
            rejectionCode = default(int);
        }
    }
}
