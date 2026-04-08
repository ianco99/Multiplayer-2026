using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Network.Messages
{
	public class NetHandshakeServer : IMessage
	{
		public Dictionary<int, Client> _clients;
		public int _acknowledgeId;
		public Client _acknowledgeClient;

		public NetHandshakeServer(Dictionary<int, Client> clients, int acknowledgeId)
		{
			_clients = new Dictionary<int, Client>(clients);

			_acknowledgeId = acknowledgeId;
			_acknowledgeClient = _clients[acknowledgeId];

			_clients.Remove(acknowledgeId);
		}

		public NetHandshakeServer()
		{
			_clients = null;
		}

		public PacketType GetMessageType()
		{
			return PacketType.HandshakeServer;
		}

		public byte[] Serialize()
		{
			List<byte> serializedData = new List<byte>();

			serializedData.AddRange(BitConverter.GetBytes((int)PacketType.HandshakeServer));

			foreach (Client client in _clients.Values)
			{
				serializedData.AddRange(BitConverter.GetBytes(client.id));

				//NAME - SIZE + DATA
				serializedData.AddRange(BitConverter.GetBytes(client.name.Length));
				serializedData.AddRange(Encoding.UTF8.GetBytes(client.name));
			}

			serializedData.AddRange(BitConverter.GetBytes(_acknowledgeId));
			serializedData.AddRange(BitConverter.GetBytes(_acknowledgeClient.name.Length));
			serializedData.AddRange(Encoding.UTF8.GetBytes(_acknowledgeClient.name));

			return serializedData.ToArray();
		}

		public static byte[] Serialize(Dictionary<int, Client> clients, int acknowledgeId)
		{
			List<byte> serializedData = new List<byte>();

			Client acknowledgeClient = clients[acknowledgeId];

			foreach (Client client in clients.Values)
			{
				serializedData.AddRange(BitConverter.GetBytes(client.id));

				//NAME - SIZE + DATA
				serializedData.AddRange(BitConverter.GetBytes(client.name.Length));
				serializedData.AddRange(Encoding.UTF8.GetBytes(client.name));
			}

			serializedData.AddRange(BitConverter.GetBytes(acknowledgeId));
			serializedData.AddRange(BitConverter.GetBytes(acknowledgeClient.name.Length));
			serializedData.AddRange(Encoding.UTF8.GetBytes(acknowledgeClient.name));

			return serializedData.ToArray();
		}

		public void LoadData(byte[] message)
		{
			_clients = new Dictionary<int, Client>();
			List<byte> nameData = new List<byte>();

			int index = 0;

			while (index < message.Length)
			{
				nameData.Clear();

				int id = BitConverter.ToInt32(message, index);
				index += 4;
				int charCount = BitConverter.ToInt32(message, index);
				index += 4;

				for (int i = index; i < index + charCount; i++)
				{
					nameData.Add(message[i]);
				}

				index += charCount;

				string name = Encoding.UTF8.GetString(nameData.ToArray());

				Client client = new Client(id, name);

				if (!_clients.ContainsKey(client.id))
				{
					_clients.Add(id, client);
				}
				else
				{
					_acknowledgeClient = client;
					_acknowledgeId = id;
				}
			}
		}

		public void LogData()
		{
			Debug.Log($"ACKNOWLEDGED: {_acknowledgeId} , {_acknowledgeClient.name}");

			Debug.Log($"CLIENT LIST:");

			foreach (Client client in _clients.Values)
			{
				Debug.Log($"{client.id} , {client.name}");
			}
		}
	}
}