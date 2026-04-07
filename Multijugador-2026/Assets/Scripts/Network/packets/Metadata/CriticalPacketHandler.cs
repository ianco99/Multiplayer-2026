using Network.interfaces;
using Network.Events;
using ianco99.ToolBox.Services;
using ianco99.ToolBox.Events;
using UnityEngine;

namespace Network.packets
{
    public class CriticalPacketHandler : IMetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public CriticalPacketHandler()
        {
            EventBus.Subscribe<ReceivedCriticalPacketEvent>(Handle);
        }

        public void Handle(in ReceivedCriticalPacketEvent receivePacketEvent)
        {
            Debug.Log("Handling critical packet");
            EventBus.Raise<AcceptCriticalPacketEvent>(receivePacketEvent.netPacket);
        }
    }
}
