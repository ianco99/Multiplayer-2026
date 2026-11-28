using ianco99.ToolBox.Events;

namespace NetBanana.Chat.Events
{
    public struct ClientBannedEvent : IEvent
    {
        public int clientID;
        public string name;
        public string term;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
            name = parameters[1] as string;
            term = parameters[2] as string;
        }

        public void Reset()
        {
            clientID = default(int);
            name = default(string);
            term = default(string);
        }
    }
}
