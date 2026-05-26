using System;
using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;

namespace NetBanana.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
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