using System;
using System.Net;

namespace Network.Messages.Handlers
{
    public class PingHandler : IMessageHandler
    {
        private Action<long, IPEndPoint> _pongCallback;

        public PingHandler(Action<long, IPEndPoint> pongCallback)
        {
            _pongCallback = pongCallback;
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            
            try
            {
                if (message is NetPing ping)
                    _pongCallback.Invoke(ping.Ticks, ip);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}