using System;
using System.Collections.Generic;
using System.Net;

namespace Network.Messages.Handlers
{
    public class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private Dictionary<int, Client> _clients;
        private Action<int, string> setClientDataMethod;
        private Action<string> setNameMethod;
        
        public HandShakeAcknowledgeHandler(ref Dictionary<int, Client> clients, Action<int, string> setClientDataMethod)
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

            setClientDataMethod.Invoke(server.acknowledgeId, server.acknowledgeClient.name);
        }
    }
}