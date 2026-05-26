using ianco99.ToolBox.Events;

namespace NetBanana.Events
{
    public struct ClientRemovedEvent : IEvent
    {
        public int ClientId;

        public void Assign(params object[] parameters)
        {
            ClientId = (int)parameters[0];
        }

        public void Reset()
        {
            ClientId = 0;
        }
    }
}
