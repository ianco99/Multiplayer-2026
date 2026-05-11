using System.Net;

namespace Network.Messages.Handlers
{
    public interface IMessageHandler
    {
        void Handle(IMessage message, IPEndPoint ip = null);
    }
}