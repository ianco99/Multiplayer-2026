using System.Net;
using NetBanana.Logs;

namespace NetBanana.Messages.Handlers
{
    public class MatchRequestRejectedHandler : IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip)
        {
            if (message is NetMatchRequestRejected rejected)
            {
                NetBananaConsole.Error($"MATCH REQUEST REJECTED: {rejected.reason}");
            }
        }
    }
}
