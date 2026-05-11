using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Messages.Handlers;
using System.Net;

namespace Network.BaseDLL
{
    internal class MatchRequestHandler : IMessageHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        public void Handle(IMessage message, IPEndPoint ip = null)
        {
            //EventBus.Raise<>
        }
    }
}
