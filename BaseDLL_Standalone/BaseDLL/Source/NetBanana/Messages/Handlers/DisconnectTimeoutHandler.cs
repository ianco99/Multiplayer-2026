using System.Net;
using NetBanana.Logs;

namespace NetBanana.Messages.Handlers
{
    public class DisconnectTimeoutHandler : IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetDisconnectTimeout notify = (NetDisconnectTimeout)message;
            NetBananaConsole.Error($"Client {notify.disconnectedClientId} disconnected abruptly (ping timeout).");
        }
    }
}
