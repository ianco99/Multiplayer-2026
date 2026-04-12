using System;
using System.Net;

namespace Network.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        private Action<string, IPEndPoint> _addClientCallback;

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
                {
                    ServerManager.Instance.AddClient(handShake.clientName, ip);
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