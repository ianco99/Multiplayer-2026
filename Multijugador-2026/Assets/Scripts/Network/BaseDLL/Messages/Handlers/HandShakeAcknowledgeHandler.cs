using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Services;
using Network.BaseDLL;

namespace Network.Messages.Handlers
{
    public class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private Action<int, string> setClientDataMethod;
        private Action<string> setNameMethod;
        
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
        NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
        
        public HandShakeAcknowledgeHandler()
        {
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetHandshakeAcknowledge acknowledge = (NetHandshakeAcknowledge)message;

            foreach (Client client in acknowledge.clients.Values)
            {
                NetworkService.AddClient(client.name, client.ipEndPoint);
            }

            //TODO: Change to eventbus
            ClientManager.SetClientData(acknowledge.acknowledgeId, acknowledge.acknowledgeClient.name, acknowledge.randSeed);
        }
    }
}