using ianco99.ToolBox.Services;
using NetBanana.Connections;
using NetBanana.Handshake;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    internal sealed class HandShakeHandler : IMessageHandler
    {
        private HandshakeProtocol HandshakeProtocol => ServiceProvider.Instance.GetService<HandshakeProtocol>();

        private readonly NetHandShake message = new NetHandShake();

        public void Handle(Peer peer, NetworkPacket packet)
        {
            message.LoadData(packet.Payload);
            HandshakeProtocol.OnClientHandshake(peer, message);
        }
    }
}
