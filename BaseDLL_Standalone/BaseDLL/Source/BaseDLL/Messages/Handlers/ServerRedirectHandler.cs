using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Messages;

namespace NetBanana.Messages.Handlers
{
    internal class ServerRedirectHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (NetworkService.IsServer) return;

            if (message is NetServerRedirect redirect)
            {
                System.Net.IPAddress addr = new System.Net.IPAddress(redirect.address);
                NetBananaConsole.Error($"REDIRECT received: connect to {addr}:{redirect.port}");
            }
        }
    }
}
