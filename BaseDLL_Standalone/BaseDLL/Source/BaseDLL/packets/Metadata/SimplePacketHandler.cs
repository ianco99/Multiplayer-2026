using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Events;
using NetBanana.interfaces;
using System;

namespace NetBanana.Packets
{
    internal class SimplePacketHandler : MetadataHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        public SimplePacketHandler()
        {
            EventBus.Subscribe<ReceivedSimplePacketEvent>(Handle);
        }

        public override void Teardown()
        {
            EventBus.UnSubscribe<ReceivedSimplePacketEvent>(Handle);
        }

        private void Handle(in ReceivedSimplePacketEvent callback)
        {
            EventBus.Raise<ExecutePacketEvent>(callback.netPacket, callback.address, callback.port);
        }

    }
}
