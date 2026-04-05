using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ReceivedImportantSortablePacketEvent : IEvent
    {
        NetworkPacket packet;
        
        public void Assign(params object[] parameters)
        {
            packet = (NetworkPacket)parameters[0];
        }

        public void Reset()
        {

        }
    }
}