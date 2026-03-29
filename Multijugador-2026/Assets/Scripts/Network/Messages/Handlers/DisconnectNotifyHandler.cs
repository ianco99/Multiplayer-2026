using System.Net;

namespace Network.Messages.Handlers
{
    public class DisconnectNotifyHandler : IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip)
        {
            ServerManager.Instance.RemoveClient(ip, true);
        }
    }
}