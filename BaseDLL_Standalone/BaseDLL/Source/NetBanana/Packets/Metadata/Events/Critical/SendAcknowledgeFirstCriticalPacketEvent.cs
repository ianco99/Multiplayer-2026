using ianco99.ToolBox.Events;
using NetBanana.Packets;

namespace NetBanana.Events
{
    public struct SendAcknowledgeFirstCriticalPacketEvent : IEvent
    {
        public NetworkPacket netPacket;
        public byte[] address;
        public int port;

        public void Assign(params object[] parameters)
        {
            netPacket = (NetworkPacket)parameters[0];
            address = (byte[])parameters[1];
            port = (int)parameters[2];
        }

        public void Reset()
        {
            netPacket = default;
            address = default;
            port = default;
        }
    }
}
