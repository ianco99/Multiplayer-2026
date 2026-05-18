using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Messages;

namespace Network.Messages.Handlers
{
    public class SpawnRequestHandler : IMessageHandler
    {
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (NetworkService.IsServer) return;
            int senderClientId = NetworkService.CurrentlyHandlingPacket.clientId;
            NetworkFactory.HandleIncomingSpawnRequest((NetSpawnRequest)message, senderClientId);
        }
    }
}
