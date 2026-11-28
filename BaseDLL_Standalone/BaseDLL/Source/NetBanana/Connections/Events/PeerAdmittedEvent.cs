using ianco99.ToolBox.Events;

namespace NetBanana.Connections.Events
{
    public struct PeerAdmittedEvent : IEvent
    {
        public int connectionID;
        public int clientID;
        public string name;
        public int role;
        public int purpose;
        public int matchID;

        public void Assign(params object[] parameters)
        {
            connectionID = (int)parameters[0];
            clientID = (int)parameters[1];
            name = parameters[2] as string;
            role = (int)parameters[3];
            purpose = (int)parameters[4];
            matchID = (int)parameters[5];
        }

        public void Reset()
        {
            connectionID = default(int);
            clientID = default(int);
            name = default(string);
            role = default(int);
            purpose = default(int);
            matchID = default(int);
        }
    }
}
