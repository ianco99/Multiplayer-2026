using NetBanana.Connections;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    internal interface IMessageHandler
    {
        void Handle(Peer peer, NetworkPacket packet);
    }
}
