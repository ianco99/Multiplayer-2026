using ianco99.ToolBox.Events;
using Network.Packets;
using System.Net;

namespace Network.Events
{
    public struct ReceivedSortablePacketEvent : IEvent
    {
        public NetworkPacket NetworkPacket;
        public int senderId;

        public void Assign(params object[] parameters)
        {
            NetworkPacket = (NetworkPacket)parameters[0];
            senderId = NetworkPacket.clientId;
        }

        public void Reset()
        {

        }
    }
}