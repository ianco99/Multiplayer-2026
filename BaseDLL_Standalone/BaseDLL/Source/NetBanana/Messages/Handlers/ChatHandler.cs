using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    public class ChatHandler : IMessageHandler
    {
        private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (!NetworkService.IsServer || NetworkService.IsRelayMode)
                return;

            NetChat chat = (NetChat)message;

            NetworkService.RelayChat(NetworkService.CurrentlyHandlingPacket.clientId, chat.senderName, chat.text);
        }
    }
}
