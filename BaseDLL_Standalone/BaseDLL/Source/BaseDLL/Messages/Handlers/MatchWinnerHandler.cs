using System.Net;
using NetBanana.Logs;

namespace NetBanana.Messages.Handlers
{
    public class MatchWinnerHandler : IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetMatchWinner notify = (NetMatchWinner)message;
            NetBananaConsole.Error($"Match winner declared: client {notify.winnerClientId}.");
        }
    }
}
