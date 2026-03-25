using System;
using System.Collections.Generic;
using System.Text;

namespace Network.Messages
{
    public class NetHandshakeAcknowledge : IMessage
    {
        private Dictionary<int, Client> _clients;

        public NetHandshakeAcknowledge(Dictionary<int, Client> clients)
        {
            _clients = clients;
        }

        public MessageType GetMessageType()
        {
            return MessageType.Handshake_Server;
        }

        public byte[] Serialize()
        {
            List<byte> serializedData = new List<byte>();

            foreach (Client client in _clients.Values)
            {
                serializedData.AddRange(BitConverter.GetBytes(client.id));
                
                //NAME - SIZE + DATA
                serializedData.AddRange(BitConverter.GetBytes(client.name.Length));
                serializedData.AddRange(Encoding.UTF8.GetBytes(client.name));
            }
            
            return serializedData.ToArray();
        }

        public void LoadData(byte[] message)
        {
            throw new System.NotImplementedException();
        }

        public void LogData()
        {
            throw new System.NotImplementedException();
        }
    }
}