using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Client.Events
{
    public struct ReplayDownloadRequestedEvent : IEvent
    {
        public string folder;

        public void Assign(params object[] parameters)
        {
            folder = parameters[0] as string;
        }

        public void Reset()
        {
            folder = default(string);
        }
    }
}
