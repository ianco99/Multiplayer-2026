using ianco99.ToolBox.Events;

namespace NetBanana.Handshake.Events
{
    public struct HandshakeAcceptedEvent : IEvent
    {
        public int clientID;
        public int role;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
            role = (int)parameters[1];
        }

        public void Reset()
        {
            clientID = default(int);
            role = default(int);
        }
    }
}
