using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Events;
using Network.interfaces;
using System;

namespace Network.Packets
{
    internal class SimplePacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public SimplePacketHandler()
        {
            EventBus.Subscribe<ReceivedSimplePacketEvent>(Handle);
        }

        private void Handle(in ReceivedSimplePacketEvent callback)
        {
            NetBananaConsole.Error("Handling simple packet of course");
            EventBus.Raise<ExecuteFirstCriticalPacketEvent>(callback.netPacket, callback.address, callback.port);
        }

    }
}
