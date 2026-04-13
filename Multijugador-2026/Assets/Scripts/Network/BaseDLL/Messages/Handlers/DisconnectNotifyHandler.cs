using System.Net;
using ianco99.ToolBox.Services;

namespace Network.Messages.Handlers
{
    public class DisconnectNotifyHandler : IMessageHandler
    {
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>(); 
        public void Handle(IMessage message, IPEndPoint ip)
        {
            ServerManager.RemoveClient(ip, true);
        }
    }
}