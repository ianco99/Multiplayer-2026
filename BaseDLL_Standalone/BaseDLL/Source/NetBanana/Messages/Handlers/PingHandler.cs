using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Packets;

namespace NetBanana.Messages.Handlers
{
    public class PingHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetworkPacket packet = PacketFactory.BuildPong(NetworkService.MyClientId);
            NetworkService.SendToConnection(packet, ip);
        }
    }
}
