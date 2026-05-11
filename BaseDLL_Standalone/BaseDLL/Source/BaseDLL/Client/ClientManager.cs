using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.BaseDLL;
using Network.Packets;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace Network
{
	public sealed class ClientManager : IService, ITickable
	{
		public bool IsPersistance => true;

		public bool initialized = false;
		public Action<byte[], IPEndPoint> OnReceiveEvent;
		private const string ElseConnectionMessageData = "Client connection";
		private const string OwnConnectionMessageData = "Your connection";

		private const float TIME_BETWEEN_PINGS = 1000;

		private readonly byte[] _connectionMessage = Encoding.UTF8.GetBytes("Client connection");

		private Dictionary<int, Client> _clients = new Dictionary<int, Client>();
		private Dictionary<int, string> _clientNames = new Dictionary<int, string>();


		public int MyID = -1;
		private string MyName = null;
		public IPAddress IPAddress { get; private set; }
		public DateTime lastPong;

		public int port { get; private set; }

		private UdpConnection _connection;

		TaskerScheduler TaskerScheduler => ServiceProvider.Instance.GetService<TaskerScheduler>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		NetworkRandomRegistry NetworkRandomRegistry => ServiceProvider.Instance.GetService<NetworkRandomRegistry>();

		private NetworkPacket packetToRead;

		public void SetClientData(int clientId, string clientName, long randSeed)
		{
			MyID = clientId;
			MyName = clientName;

			NetworkService.RandSeed = randSeed;
          
			NetworkService.Connections.Add(-1, new Client(-1, "Server"));
			NetworkService.Connections.Add(clientId, new Client(clientId, clientName));
          
			// Pass 'false' for isServer
			NetworkRandomRegistry.SetSeed(randSeed, -1, false); 
			NetworkRandomRegistry.SetSeed(randSeed, clientId, false); 
		}

		public void AddClientToList(int clientId, string clientName)
		{
			if (!_clientNames.ContainsKey(clientId))
			{
                NetBananaConsole.Log("added client to list");
				_clientNames.Add(clientId, clientName);
			}
		}

		public void SendToServer(NetworkPacket netPacket)
		{
			PacketHandler.RegisterPacketToSend(netPacket);

			_connection.Send(netPacket.SerializePacket());
		}

		private void PingCallback()
		{
			NetworkPacket packet = PacketFactory.BuildPingClient();
			_connection.Send(packet.SerializePacket());

			TaskerScheduler.Schedule(PingCallback, TIME_BETWEEN_PINGS);
		}

		public void Tick(float deltaTime)
		{
			// PacketMetadata data;
			// if (Input.GetKeyDown(KeyCode.Alpha1))
			// {
			// 	data = PacketMetadata.CriticalEncrypted;
			// 	NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
			// 		-1,
			// 		BitConverter.GetBytes(Random.Range(0, 20024524545525234)));
			//
			// 	if (!IsServer)
			// 		SendToServer(packet);
			// 	else
			// 		SendToConnection(packet, Connections[0].ipEndPoint);
			// }

			//if (Input.GetKeyDown(KeyCode.Alpha2))
			//{
			//	data = PacketMetadata.CriticalEncrypted;
			//	NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 1, ClientManager.MyID,
			//		new byte[0]);

			//	SendToServer(packet);
			//}

			//if (Input.GetKeyDown(KeyCode.Alpha3))
			//{
			//	data = PacketMetadata.Critical;
			//	NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 2, ClientManager.MyID,
			//		new byte[0]);
			//	SendToServer(packet);
			//}

			//if (Input.GetKeyDown(KeyCode.Alpha4))
			//{
			//	data = PacketMetadata.ImportantSortable;
			//	NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping,
			//		data,
			//		packetId: 3, ClientManager.MyID, new byte[0]);

			//	SendToServer(packet);
			//}

			//if (Input.GetKeyDown(KeyCode.Alpha5))
			//{
			//	data = PacketMetadata.Sortable;
			//	NetworkPacket packet =
			//		PacketFactory.GetCustomPacket(PacketType.Ping, data, 10, ClientManager.MyID, new byte[0]);
			//	SendToServer(packet);
			//}
		}
	}
}