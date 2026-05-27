using System.Net;
using System.Numerics;
using BaseDLL.Source.BaseDLL;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Messages;

namespace NetBanana.Messages.Handlers
{
    public class SpawnRequestHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (NetworkService.IsServer) return;
            int senderClientId = NetworkService.CurrentlyHandlingPacket.clientId;
            NetSpawnRequest request = (NetSpawnRequest)message;
        }
    }
}
