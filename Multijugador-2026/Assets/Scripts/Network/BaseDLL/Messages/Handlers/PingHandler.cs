using System;
using System.Net;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.BaseDLL;

namespace Network.Messages.Handlers
{
    public class PingHandler : IMessageHandler
    {
        private Action<long, IPEndPoint> _pongCallback;

        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>(); 
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                var diff = DateTime.UtcNow - NetworkService.lastPing;
                //int id = NetworkService._ipToId[ip];
                //NetworkService.Connections[id].UpdatePing(DateTime.UtcNow);
                //NetworkService.Connections[id].UpdatePingElapsed(0);
                NetBananaConsole.Log("MS: " + diff.Milliseconds);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}