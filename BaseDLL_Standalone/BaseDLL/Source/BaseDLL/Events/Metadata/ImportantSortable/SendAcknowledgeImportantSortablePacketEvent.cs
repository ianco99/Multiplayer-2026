using ianco99.ToolBox.Events;
using NetBanana.Packets;

namespace NetBanana.Events
{
    internal struct SendAcknowledgeImportantSortablePacketEvent : IEvent
    {
        public PacketType packetType;
        public uint packetID;
        public int clientId;
        public void Assign(params object[] parameters)
        {
            packetType = (PacketType)parameters[0];
            packetID = (uint)parameters[1];
            clientId = (int)parameters[2];
        }

        public void Reset()
        {
            packetType = default;
            packetID = default;
            clientId = default;
        }
    }
}
