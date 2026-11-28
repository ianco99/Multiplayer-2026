using ianco99.ToolBox.Events;

namespace NetBanana.Session.Events
{
    public struct MatchStartedEvent : IEvent
    {
        public int matchSeed;

        public void Assign(params object[] parameters)
        {
            matchSeed = (int)parameters[0];
        }

        public void Reset()
        {
            matchSeed = default(int);
        }
    }
}
