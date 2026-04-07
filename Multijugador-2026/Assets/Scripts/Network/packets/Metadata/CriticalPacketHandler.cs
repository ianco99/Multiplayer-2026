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
            EventBus.Subscribe<ReceivedFirstCriticalPacketEvent>(HandleFirst);
        }

        public void Handle(in ReceivedCriticalPacketEvent receivePacketEvent)
        {
            Debug.Log("Handling critical packet");
            EventBus.Raise<AcceptCriticalPacketEvent>(receivePacketEvent.netPacket);
        }
        
        public void HandleFirst(in ReceivedFirstCriticalPacketEvent receiveFirstPacketEvent)
        {
            
            Debug.Log("Handling first critical packet");
            EventBus.Raise<AcceptFirstCriticalPacketEvent>(receiveFirstPacketEvent.netPacket, receiveFirstPacketEvent.IPEndPoint);
        }
    }
}
