using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ReceivedImportantPacketEvent : IEvent
    {

        public void Assign(params object[] parameters)
        {
        }

        public void Reset()
        {

        }
    }
}