using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    struct CreatedPacketTypeClassEvent : IEvent
    {
        public PacketType PacketType;
        public void Assign(params object[] parameters)
        {
            PacketType = (PacketType)parameters[0];
        }

        public void Reset()
        {
            PacketType = default(PacketType);
        }
    }
}
