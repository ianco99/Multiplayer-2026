using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using UnityEngine;

namespace Network.packets
{
    public class SortableHandler : IMetadataHandler
    {
        Dictionary<PacketType, uint> _receivedTypesIds = new Dictionary<PacketType, uint>();

        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        public SortableHandler()
        {
            EventBus.Subscribe<ReceivedSortablePacketEvent>(Handle);
            EventBus.Subscribe<AcceptSortablePacketEvent>(Execute);
        }

        public void Handle(in ReceivedSortablePacketEvent receivePacketEvent)
        {
            PacketType packetType = receivePacketEvent.NetworkPacket.packetType;
            
            if (_receivedTypesIds.TryGetValue(packetType, out var id))
            {
                if (id < receivePacketEvent.NetworkPacket.packetId)
                {
                    _receivedTypesIds[packetType] = receivePacketEvent.NetworkPacket.packetId;
                    
                    EventBus.Raise<AcceptSortablePacketEvent>(receivePacketEvent.NetworkPacket);                    
                }
            }
            
            Debug.Log("Handling sortable packet");
        }

        public void Execute(in AcceptSortablePacketEvent receivePacketEvent)
        {
            
        }
    }
}
