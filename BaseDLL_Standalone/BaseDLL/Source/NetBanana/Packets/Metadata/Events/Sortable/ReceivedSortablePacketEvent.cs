using ianco99.ToolBox.Events;
using NetBanana.Packets;
using System.Net;

namespace NetBanana.Events
{
    public struct ReceivedSortablePacketEvent : IEvent
    {
        public NetworkPacket NetworkPacket;
        public byte[] address;
        public int port;

        public void Assign(params object[] parameters)
        {
            NetworkPacket = (NetworkPacket)parameters[0];
            address = (byte[])parameters[1];
            port = (int)parameters[2];
        }

        public void Reset()
        {
            NetworkPacket = default;
            address = default;
            port = default;
        }
    }
}