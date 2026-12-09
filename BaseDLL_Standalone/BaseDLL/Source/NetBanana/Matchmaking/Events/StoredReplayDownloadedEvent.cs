using ianco99.ToolBox.Events;

namespace NetBanana.Matchmaking.Events
{
    public struct StoredReplayDownloadedEvent : IEvent
    {
        public int replayID;

        public void Assign(params object[] parameters)
        {
            replayID = (int)parameters[0];
        }

        public void Reset()
        {
            replayID = default(int);
        }
    }
}
