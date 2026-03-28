using System;
using System.Net;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class PongHandler : IMessageHandler
    {
        public void Handle(IMessage message, IPEndPoint ip)
        {
            TimeSpan diff = DateTime.UtcNow - ClientManager.Instance.lastPong;
            ClientManager.Instance.lastPong = DateTime.UtcNow;

            Debug.Log("MS: " + diff.Milliseconds);
        }
    }
}