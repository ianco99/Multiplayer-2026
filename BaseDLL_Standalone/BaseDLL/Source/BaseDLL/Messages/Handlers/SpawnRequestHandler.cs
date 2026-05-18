using System.Net;
using ianco99.ToolBox.Services;
using Network.Messages;

namespace Network.Messages.Handlers
{
    public class SpawnRequestHandler : IMessageHandler
    {
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetworkFactory.HandleSpawnRequest((NetSpawnRequest)message, ip);
        }
    }
}
