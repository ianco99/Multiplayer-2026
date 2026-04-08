using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ReceivedImportantSortablePacketEvent : IEvent
    {
        public NetworkPacket netPacket;
        
        public void Assign(params object[] parameters)
        {
            netPacket = (NetworkPacket)parameters[0];
        }

        public void Reset()
        {
            netPacket = default;
        }
    }
}