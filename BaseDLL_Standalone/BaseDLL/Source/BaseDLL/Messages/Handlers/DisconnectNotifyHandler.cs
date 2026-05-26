using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;

namespace NetBanana.Messages.Handlers
{
    public class DisconnectNotifyHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>(); 
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetworkService.RemoveClient(ip, true);
        }
    }
}