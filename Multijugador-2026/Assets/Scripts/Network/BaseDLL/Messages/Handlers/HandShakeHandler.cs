using System;
using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;

namespace Network.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        private Action<string, IPEndPoint> _addClientCallback;

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
                {
                    NetworkService.AddClient(handShake.clientName, ip);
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