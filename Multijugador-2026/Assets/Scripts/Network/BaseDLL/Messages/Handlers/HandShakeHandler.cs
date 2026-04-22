using System;
using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using UnityEngine;

namespace Network.Messages.Handlers
{
    public class HandShakeHandler : IMessageHandler
    {
        ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();

        public void Handle(IMessage message, IPEndPoint ip)
        {
            try
            {
                if (message is NetHandShake handShake)
                {
                    ServerManager.AddClient(handShake.clientName, ip);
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