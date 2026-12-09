using ianco99.ToolBox.Events;

namespace NetBanana.Session.Events
{
    public struct MatchResumedEvent : IEvent
    {
        public int resumedClientID;

        public void Assign(params object[] parameters)
        {
            resumedClientID = (int)parameters[0];
        }

        public void Reset()
        {
            resumedClientID = default(int);
        }
    }
}
