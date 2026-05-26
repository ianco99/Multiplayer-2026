using ianco99.ToolBox.Events;
using NetBanana.Packets;

namespace NetBanana.Events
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
