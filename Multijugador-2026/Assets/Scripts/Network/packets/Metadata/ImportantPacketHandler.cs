using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using UnityEngine;

namespace Network.packets
{
    public class ImportantPacketHandler : IMetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public ImportantPacketHandler()
        {
            EventBus.Subscribe<ReceivedImportantPacketEvent>(Handle);
        }

        public void Handle(in ReceivedImportantPacketEvent receivePacketEvent)
        {
            Debug.Log("Handling important packet");
        }
    }
}
