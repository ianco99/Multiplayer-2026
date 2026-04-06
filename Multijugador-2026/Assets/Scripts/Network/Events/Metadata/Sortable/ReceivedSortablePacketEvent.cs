using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ReceivedSortablePacketEvent : IEvent
    {
        public NetworkPacket NetworkPacket;
        
        public void Assign(params object[] parameters)
        {
            NetworkPacket = (NetworkPacket)parameters[0];
        }

        public void Reset()
        {

        }
    }
}