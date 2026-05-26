using System.Net;

namespace NetBanana.Messages.Handlers
{
    public interface IMessageHandler
    {
        void Handle(IMessage message, IPEndPoint ip);
    }
}