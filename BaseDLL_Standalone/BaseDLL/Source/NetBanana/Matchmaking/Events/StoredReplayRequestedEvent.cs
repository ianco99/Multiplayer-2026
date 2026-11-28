using ianco99.ToolBox.Events;

namespace NetBanana.Matchmaking.Events
{
    public struct StoredReplayRequestedEvent : IEvent
    {
        public int clientID;
        public int replayID;

        public void Assign(params object[] parameters)
        {
            clientID = (int)parameters[0];
            replayID = (int)parameters[1];
        }

        public void Reset()
        {
            clientID = default(int);
            replayID = default(int);
        }
    }
}
