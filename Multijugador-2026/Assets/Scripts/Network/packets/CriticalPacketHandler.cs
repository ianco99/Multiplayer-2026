using Network.interfaces;
using Network.Events;
using ianco99.ToolBox.Services;
using ianco99.ToolBox.Events;

namespace Network.packets
{
    public class CriticalPacketHandler : IMetadataHandler<ReceivedCriticalPacketEvent>
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public CriticalPacketHandler()
        {

        }

        public void Handle(in ReceivedCriticalPacketEvent receivePacketEvent)
        {

        }
    }
}
