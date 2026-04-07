using System;
using System.Net;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class PingHandler : IMessageHandler
    {
        private Action<long, IPEndPoint> _pongCallback;

        public PingHandler()
        {
            
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                var diff = DateTime.UtcNow - ServerManager.Instance.lastPing;
                int id = ServerManager.Instance._ipToId[ip];
                ServerManager.Instance._clients[id].UpdatePing(DateTime.UtcNow);
                ServerManager.Instance._clients[id].UpdatePingElapsed(0);
                Debug.Log("MS: " + diff.Milliseconds);

                NetPong netPong = new NetPong();
                //ServerManager.Instance.SendToClient(netPong.Serialize(), ip);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}