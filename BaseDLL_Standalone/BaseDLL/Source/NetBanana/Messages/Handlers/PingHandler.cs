using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;
using NetBanana.Ping;

namespace NetBanana.Messages.Handlers
{
    internal sealed class PingHandler : IMessageHandler
    {
        private PingMonitor PingMonitor => ServiceProvider.Instance.GetService<PingMonitor>();

        private readonly NetPing message = new NetPing();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            PingMonitor.OnPing(peer, message.SentTicks);
        }
    }
}
