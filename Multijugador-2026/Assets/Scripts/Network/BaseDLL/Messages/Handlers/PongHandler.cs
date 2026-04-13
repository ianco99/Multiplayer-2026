using System;
using System.Net;
using ianco99.ToolBox.Services;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class PongHandler : IMessageHandler
    {
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            TimeSpan diff = DateTime.UtcNow - ClientManager.lastPong;
            ClientManager.lastPong = DateTime.UtcNow;

            Debug.Log("MS: " + diff.Milliseconds);
        }
    }
}