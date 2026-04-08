using System.Collections.Generic;
using System.Net;

namespace Network.Messages.Handlers
{
    public class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private Dictionary<int, Client> _clients;
        private int _id;
        private string _name;
        
        public HandShakeAcknowledgeHandler(ref Dictionary<int, Client> clients, ref int id, ref string name)
        {
            _clients = clients;
            _id = id;
            _name = name;
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetHandshakeServer server = (NetHandshakeServer)message;

            foreach (Client client in server._clients.Values)
            {
                _clients.Add(client.id, client);
            }

            _id = server._acknowledgeId;
            _name = server._acknowledgeClient.name;
        }
    }
}