using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System;
using UnityEngine;

namespace Network.packets
{
    public class ImportantSortablePacketHandler : IMetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        public ImportantSortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantSortablePacketEvent>(Handle);
        }

        public void Handle(in ReceivedImportantSortablePacketEvent receivePacketEvent)
        {
            Debug.Log("Handling important-sortable packet");
        }
    }
}
