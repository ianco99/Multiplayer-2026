using ianco99.ToolBox.Events;

namespace Shooter.Architecture.Client.Events
{
    public struct ArenaRequestedEvent : IEvent
    {
        public string sceneName;

        public void Assign(params object[] parameters)
        {
            sceneName = parameters[0] as string;
        }

        public void Reset()
        {
            sceneName = default(string);
        }
    }
}
