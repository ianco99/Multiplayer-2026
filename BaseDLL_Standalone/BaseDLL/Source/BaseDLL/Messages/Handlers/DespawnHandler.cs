using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Messages;

namespace NetBanana.Messages.Handlers
{
    public class DespawnHandler : IMessageHandler
    {
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetworkFactory.HandleDespawn((NetDespawn)message);
        }
    }
}
