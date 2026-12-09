using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;
using NetBanana.Ping;

namespace NetBanana.Messages.Handlers
{
    internal sealed class PongHandler : IMessageHandler
    {
        private PingMonitor PingMonitor => ServiceProvider.Instance.GetService<PingMonitor>();

        private readonly NetPong message = new NetPong();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            PingMonitor.OnPong(peer, message.EchoedTicks);
        }
    }
}
