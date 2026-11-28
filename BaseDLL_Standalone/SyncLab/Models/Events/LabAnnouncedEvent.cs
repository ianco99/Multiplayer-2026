using ianco99.ToolBox.Events;

namespace SyncLab.Models.Events
{
    public struct LabAnnouncedEvent : IEvent
    {
        public string text;

        public void Assign(params object[] parameters)
        {
            text = parameters[0] as string;
        }

        public void Reset()
        {
            text = default(string);
        }
    }
}
