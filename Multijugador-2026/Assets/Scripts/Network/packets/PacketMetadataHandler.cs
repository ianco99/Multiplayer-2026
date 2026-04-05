using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;

namespace Network.packets
{
    public class PacketMetadataHandler<TReceivedMetadataEvent>
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public PacketMetadataHandler()
        {
            //EventBus.Subscribe<TReceivedMetadataEvent>();
        }

    }
}
