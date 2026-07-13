using ianco99.ToolBox.Services;
using NetBanana.Logs;
using System;
using System.Net;

namespace NetBanana.Messages.Handlers
{
    public class PongHandler : IMessageHandler
    {
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            TimeSpan diff = DateTime.UtcNow - ClientManager.lastPong;
            ClientManager.lastPong = DateTime.UtcNow;

            NetBananaConsole.Log("MS: " + diff.Milliseconds);
        }
    }
}