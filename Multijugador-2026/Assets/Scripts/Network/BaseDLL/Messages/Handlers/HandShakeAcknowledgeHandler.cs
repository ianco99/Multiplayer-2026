using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Services;

namespace Network.Messages.Handlers
{
    public class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private Dictionary<int, Client> _clients;
        private Action<int, string> setClientDataMethod;
        private Action<string> setNameMethod;
        
        ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
        
        public HandShakeAcknowledgeHandler(ref Dictionary<int, Client> clients)
        {
            _clients = clients;
            this.setClientDataMethod = setClientDataMethod;
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetHandshakeServer server = (NetHandshakeServer)message;

            foreach (Client client in server.clients.Values)
            {
                _clients.Add(client.id, client);
            }

            //TODO: Change to eventbus
            ClientManager.SetClientData(server.acknowledgeId, server.acknowledgeClient.name);
            setClientDataMethod.Invoke(server.acknowledgeId, server.acknowledgeClient.name);
        }
    }
}