using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;

namespace Network.packets
{
    public class SortableHandler : IMetadataHandler<ReceivedSortablePacketEvent>
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        public SortableHandler()
        {
            EventBus.Subscribe<ReceivedSortablePacketEvent>(Handle);
        }

        public void Handle(in ReceivedSortablePacketEvent receivePacketEvent)
        {

        }
    }
}
