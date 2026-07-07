using NetBanana.Logs;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetBanana.Messages
{
	public class NetHandshakeAcknowledge : BaseMessage
	{
		public Dictionary<int, Client> clients;
		public int acknowledgeId;
		public Client acknowledgeClient;
		public long randSeed;

		public NetHandshakeAcknowledge(Dictionary<int, Client> clients, int acknowledgeId) : base(PacketType.HandshakeServer)
		{
			this.clients = new Dictionary<int, Client>(clients);

			this.acknowledgeId = acknowledgeId;
			acknowledgeClient = this.clients[acknowledgeId];

			this.clients.Remove(acknowledgeId);
		}

		public NetHandshakeAcknowledge() : base(PacketType.HandshakeServer)
		{
			clients = null;
		}

		public override byte[] Serialize()
		{
			List<byte> serializedData = new List<byte>();

			serializedData.AddRange(BitConverter.GetBytes(PacketType.HandshakeServer.Value));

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

			serializedData.AddRange(BitConverter.GetBytes(randSeed));
			
			return serializedData.ToArray();
		}

		public static byte[] Serialize(Dictionary<int, Client> clients, int acknowledgeId, long randSeed)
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
			
			serializedData.AddRange(BitConverter.GetBytes(randSeed));

			return serializedData.ToArray();
		}

		public override void LoadData(byte[] message)
		{
			clients = new Dictionary<int, Client>();
			List<byte> nameData = new List<byte>();

			int index = 0;

			while (index < message.Length - sizeof(long))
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

				if (!clients.ContainsKey(client.id))
				{
					clients.Add(id, client);
				}
				else
				{
					acknowledgeClient = client;
					acknowledgeId = id;
				}
			}
			
			randSeed = BitConverter.ToInt64(message, index);
		}

		public override void LogData()
		{
            NetBananaConsole.Log($"ACKNOWLEDGED: {acknowledgeId} , {acknowledgeClient.name}");

            NetBananaConsole.Log($"CLIENT LIST:");

			foreach (Client client in clients.Values)
			{
				NetBananaConsole.Log($"{client.id} , {client.name}");
			}
			
			NetBananaConsole.Log($"SEED:" + randSeed);
		}
	}
}