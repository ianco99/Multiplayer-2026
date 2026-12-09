using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Handshake;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    internal sealed class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private HandshakeProtocol HandshakeProtocol => ServiceProvider.Instance.GetService<HandshakeProtocol>();

        private readonly NetHandshakeAcknowledge message = new NetHandshakeAcknowledge();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            HandshakeProtocol.OnServerHandshake(peer, message);
        }
    }
}
