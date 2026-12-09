using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Client.Events
{
    public struct ReplaySavedEvent : IEvent
    {
        public string path;

        public void Assign(params object[] parameters)
        {
            path = parameters[0] as string;
        }

        public void Reset()
        {
            path = default(string);
        }
    }
}
