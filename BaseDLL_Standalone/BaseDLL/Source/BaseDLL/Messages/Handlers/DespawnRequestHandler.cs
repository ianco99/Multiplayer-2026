using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Messages;

namespace NetBanana.Messages.Handlers
{
    public class DespawnRequestHandler : IMessageHandler
    {
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetworkFactory.HandleDespawnRequest((NetDespawnRequest)message, ip);
        }
    }
}
