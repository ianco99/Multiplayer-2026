using ianco99.ToolBox.Events;

namespace NetBanana.Connections.Events
{
    public struct PeerConnectedEvent : IEvent
    {
        public int connectionID;

        public void Assign(params object[] parameters)
        {
            connectionID = (int)parameters[0];
        }

        public void Reset()
        {
            connectionID = default(int);
        }
    }
}
