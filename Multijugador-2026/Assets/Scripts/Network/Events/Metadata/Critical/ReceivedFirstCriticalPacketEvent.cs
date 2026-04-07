using System.Net;
using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ReceivedFirstCriticalPacketEvent : IEvent
    {
        public NetworkPacket netPacket;
        public IPEndPoint IPEndPoint;
        
        public void Assign(params object[] parameters)
        {
            netPacket = (NetworkPacket)parameters[0];
            IPEndPoint = (IPEndPoint)parameters[1];
        }

        public void Reset()
        {
            netPacket = default;
            IPEndPoint = default;
        }
    }
}