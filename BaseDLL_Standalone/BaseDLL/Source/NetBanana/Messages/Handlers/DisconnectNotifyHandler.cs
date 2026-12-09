using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    internal sealed class DisconnectNotifyHandler : IMessageHandler
    {
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        private readonly NetDisconnectNotify message = new NetDisconnectNotify();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            NetworkService.OnDisconnectNotify(peer, message.Reason, message.Text);
        }
    }
}
