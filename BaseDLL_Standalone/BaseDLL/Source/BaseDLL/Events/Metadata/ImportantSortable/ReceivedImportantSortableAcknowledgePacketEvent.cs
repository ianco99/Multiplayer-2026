using ianco99.ToolBox.Events;
using NetBanana.Packets;

namespace NetBanana.Events
{
    struct ReceivedImportantSortableAcknowledgePacketEvent : IEvent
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
