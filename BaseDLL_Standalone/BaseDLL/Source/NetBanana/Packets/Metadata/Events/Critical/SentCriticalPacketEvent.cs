using ianco99.ToolBox.Events;
using NetBanana.Packets;

namespace NetBanana.Events
{
    public struct SentCriticalPacketEvent : IEvent
    {
        public NetworkPacket netPacket;
        public int recipientId;

        public void Assign(params object[] parameters)
        {
            netPacket = (NetworkPacket)parameters[0];
            recipientId = (int)parameters[1];
        }

        public void Reset()
        {
            netPacket = default;
            recipientId = default;
        }
    }
}
