using System;
using System.Net;
using ianco99.ToolBox.Services;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class PingHandler : IMessageHandler
    {
        private Action<long, IPEndPoint> _pongCallback;

        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>(); 
        public PingHandler()
        {
            
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                var diff = DateTime.UtcNow - ServerManager.lastPing;
                int id = ServerManager._ipToId[ip];
                ServerManager._clients[id].UpdatePing(DateTime.UtcNow);
                ServerManager._clients[id].UpdatePingElapsed(0);
                Debug.Log("MS: " + diff.Milliseconds);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}