using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;

namespace NetBanana.Packets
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
