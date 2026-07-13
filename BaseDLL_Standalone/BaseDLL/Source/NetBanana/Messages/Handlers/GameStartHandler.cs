using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Logs;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    internal class GameStartHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        public void Handle(IMessage message, IPEndPoint ip)
        {
            if(NetworkService.IsServer)
            {
                NetBananaConsole.Error("Possible cheating detected");
            }
            else
            {
                
            }
        }
    }
}
