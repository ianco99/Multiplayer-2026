using ianco99.ToolBox.Events;

namespace NetBanana.Logs.Events
{
    public struct ConsoleLogEvent : IEvent
    {
        public string message;

        public void Assign(params object[] parameters)
        {
            message = parameters[0] as string;
        }

        public void Reset()
        {
            message = default(string);
        }
    }
}