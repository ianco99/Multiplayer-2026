using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Packets;
using System;

namespace Network.packets
{
    public class ImportantSortablePacketHandler : IMetadataHandler<ReceivedImportantSortablePacketEvent>
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        public ImportantSortablePacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantSortablePacketEvent>(Handle);
        }

        public void Handle(in ReceivedImportantSortablePacketEvent receivePacketEvent)
        {

        }
    }
}
