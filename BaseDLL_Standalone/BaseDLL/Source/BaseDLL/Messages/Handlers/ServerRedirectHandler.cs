using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Messages.Handlers;
using System.Net;

namespace Network.BaseDLL
{
    internal class ServerRedirectHandler : IMessageHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        
        public void Handle(IMessage message, IPEndPoint ip = null)
        {
            NetBananaConsole.Error("REDIRECTING TO SERVER");
        }
    }
}
