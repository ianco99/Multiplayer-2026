using NetBanana.Connections;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    public interface IMessageHandler
    {
        void Handle(Peer peer, NetworkPacket packet);
    }
}
