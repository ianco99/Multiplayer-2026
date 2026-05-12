using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
    public struct ExecuteFirstCriticalPacketEvent : IEvent
    {
        public NetworkPacket netPacket;
        public int senderId;
        public void Assign(params object[] parameters)
        {
            netPacket = (NetworkPacket)parameters[0];
            senderId = (int)parameters[1];
        }

        public void Reset()
        {
            netPacket = default;
            senderId = default;
        }
    }
}