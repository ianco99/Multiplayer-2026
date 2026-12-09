using ianco99.ToolBox.Events;

namespace NetBanana.Disconnects.Events
{
    public struct DisconnectedByServerEvent : IEvent
    {
        public int reason;
        public string text;

        public void Assign(params object[] parameters)
        {
            reason = (int)parameters[0];
            text = parameters[1] as string;
        }

        public void Reset()
        {
            reason = default(int);
            text = default(string);
        }
    }
}
