using ianco99.ToolBox.Events;

namespace NetBanana.Matchmaking.Events
{
    public struct RunningMatchesRequestedEvent : IEvent
    {
        public int clientID;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
        }

        public void Reset()
        {
            clientID = 0;
        }
    }
}
