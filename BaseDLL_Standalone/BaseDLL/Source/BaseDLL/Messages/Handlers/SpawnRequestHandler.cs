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
        NetworkFactory NetworkFactory => ServiceProvider.Instance.GetService<NetworkFactory>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        SmollNetworkFactory SmollNetworkFactory => ServiceProvider.Instance.GetService<SmollNetworkFactory>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (NetworkService.IsServer) return;
            int senderClientId = NetworkService.CurrentlyHandlingPacket.clientId;
            NetSpawnRequest request = (NetSpawnRequest)message;
            SmollNetObject newObj = SmollNetworkFactory.RequestSpawn(request.TypeId, Vector3.Zero, Vector3.One);
            NetworkFactory.HandleSpawnApproval(new NetSpawnApproval(-1, request.TypeId, NetworkService._ipToId[ip], request.InitialState));
            //NetworkFactory.HandleIncomingSpawnRequest((NetSpawnRequest)message, senderClientId);
        }
    }
}
