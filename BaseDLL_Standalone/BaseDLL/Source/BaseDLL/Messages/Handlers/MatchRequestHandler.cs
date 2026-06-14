using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.Messages;
using NetBanana.Messages.Handlers;
using System;
using System.Net;

namespace NetBanana.BaseDLL
{
    internal class MatchRequestHandler : IMessageHandler
    {
        EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        public void Handle(IMessage message, IPEndPoint ip = null)
        {
            try
            {
                if (message is NetMatchRequest handShake)
                {
                    NetBananaConsole.Error("we need to add the client now");
                    ServerManager.AddClient(handShake.clientName, ip);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}
