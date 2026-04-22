using System;
using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
                {
                    Debug.Log("waoskers");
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