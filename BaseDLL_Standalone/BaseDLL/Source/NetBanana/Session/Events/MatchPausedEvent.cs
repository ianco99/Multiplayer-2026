using ianco99.ToolBox.Events;

namespace NetBanana.Session.Events
{
    public struct MatchPausedEvent : IEvent
    {
        public int pausedForClientID;
        public int secondsLeft;

        public void Assign(params object[] parameters)
        {
            pausedForClientID = (int)parameters[0];
            secondsLeft = (int)parameters[1];
        }

        public void Reset()
        {
            pausedForClientID = default(int);
            secondsLeft = default(int);
        }
    }
}
