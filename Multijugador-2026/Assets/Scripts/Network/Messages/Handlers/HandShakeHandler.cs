using System;
using System.Net;

namespace Network.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        private Action<string, IPEndPoint> _addClientCallback;

        public HandShakeHandler(Action<string, IPEndPoint> addClientCallback)
        {
            _addClientCallback = addClientCallback;
        }

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
                    _addClientCallback.Invoke(handShake.data.ToString(), ip);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}