using ianco99.ToolBox.Events;

namespace NetBanana.Session.Events
{
    public struct MatchEndedEvent : IEvent
    {
        public int winnerClientID;
        public int endReason;

        public void Assign(params object[] parameters)
        {
            winnerClientID = (int)parameters[0];
            endReason = (int)parameters[1];
        }

        public void Reset()
        {
            winnerClientID = default(int);
            endReason = default(int);
        }
    }
}
