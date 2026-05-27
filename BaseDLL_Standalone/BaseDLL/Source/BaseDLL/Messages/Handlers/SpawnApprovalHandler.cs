using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Messages;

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
