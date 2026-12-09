using ianco99.ToolBox.Events;

namespace NetBanana.Disconnects.Events
{
    public struct RemotePeerTimedOutEvent : IEvent
    {
        public int timedOutClientID;

        public void Assign(params object[] parameters)
        {
            timedOutClientID = (int)parameters[0];
        }

        public void Reset()
        {
            timedOutClientID = default(int);
        }
    }
}
