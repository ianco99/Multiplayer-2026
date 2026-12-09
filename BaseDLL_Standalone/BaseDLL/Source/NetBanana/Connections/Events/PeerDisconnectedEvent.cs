using ianco99.ToolBox.Events;

namespace NetBanana.Connections.Events
{
    public struct PeerDisconnectedEvent : IEvent
    {
        public int connectionID;
        public int clientID;
        public int reason;
        public bool wasAdmitted;

        public void Assign(params object[] parameters)
        {
            connectionID = (int)parameters[0];
            clientID = (int)parameters[1];
            reason = (int)parameters[2];
            wasAdmitted = (bool)parameters[3];
        }

        public void Reset()
        {
            connectionID = default(int);
            clientID = default(int);
            reason = default(int);
            wasAdmitted = default(bool);
        }
    }
}
