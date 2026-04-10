using System.Net;

namespace Network.Messages.Handlers
{
    public interface IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip = null);
    }
}