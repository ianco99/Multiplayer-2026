using System.Collections.Generic;
using System.Net;

namespace Network.Messages.Handlers
{
    public class HandShakeAcknowledgeHandler : IMessageHandler
    {
        private Dictionary<int, string> _clients;
        private int _id;
        private string _name;
        
        public HandShakeAcknowledgeHandler(ref Dictionary<int, string> clients, ref int id, ref string name)
        {
            _clients = clients;
            _id = id;
            _name = name;
        }
        
        public void Handle(IMessage message, IPEndPoint ip)
        {
            NetHandshakeAcknowledge acknowledge = (NetHandshakeAcknowledge)message;

            foreach (Client client in acknowledge._clients.Values)
            {
                _clients.Add(client.id, client.name);
            }

            _id = acknowledge._acknowledgeId;
            _name = acknowledge._acknowledgeClient.name;
        }
    }
}