using ianco99.ToolBox.Events;

namespace NetBanana.Ping.Events
{
    public struct PeerTimedOutEvent : IEvent
    {
        public int connectionID;
        public int clientID;

        public void Assign(params object[] parameters)
        {
            connectionID = (int)parameters[0];
            clientID = (int)parameters[1];
        }

        public void Reset()
        {
            connectionID = default(int);
            clientID = default(int);
        }
    }
}
