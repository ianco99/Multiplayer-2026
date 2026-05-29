using NetBanana.Logs;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    public class SpawnApprovalHandler : IMessageHandler
    {

        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetBananaConsole.Log("NETBANANA: Client authoritative spawn");
        }
    }
}
