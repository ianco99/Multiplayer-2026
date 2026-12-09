using ianco99.ToolBox.Events;

namespace NetBanana.Matchmaking.Events
{
    public struct SpectateRequestedEvent : IEvent
    {
        public int clientID;
        public int matchID;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
            matchID = (int)parameters[1];
        }

        public void Reset()
        {
            clientID = 0;
            matchID = 0;
        }
    }
}
