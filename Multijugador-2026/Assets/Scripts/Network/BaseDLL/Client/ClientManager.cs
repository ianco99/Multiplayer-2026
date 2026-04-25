using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.BaseDLL.Events.Metadata;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Messages.Handlers;
using Network.Packets;
using UnityEngine;

namespace Network
{
	internal sealed class ClientManager : IService
	{
		public bool IsPersistance => true;

		[SerializeField] private GameObject playerObject;
		public bool initialized = false;
		public Action<byte[], IPEndPoint> OnReceiveEvent;
		private const string ElseConnectionMessageData = "Client connection";
		private const string OwnConnectionMessageData = "Your connection";

		private const float TIME_BETWEEN_PINGS = 1000;

		private readonly byte[] _connectionMessage = Encoding.UTF8.GetBytes("Client connection");
		private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

		private Dictionary<int, Client> _clients = new Dictionary<int, Client>();
		private Dictionary<int, string> _clientNames = new Dictionary<int, string>();


		public int MyID = -1;
		private string MyName = null;
		public IPAddress IPAddress { get; private set; }
		public DateTime lastPong;

		public int port { get; private set; }

		private UdpConnection _connection;

		TaskScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskScheduler>();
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
				Debug.Log("added client to list");
				_clientNames.Add(clientId, clientName);
			}
		}

		public void SendToServer(NetworkPacket netPacket)
		{
			PacketHandler.RegisterPacketToSend(netPacket);

			_connection.Send(netPacket.SerializePacket());
		}

		void Update()
		{
			// Flush the data in main thread
			if (_connection != null)
			{
				_connection.FlushReceiveData();

				ServiceProvider.Instance.GetService<TaskScheduler>().Tick(Time.deltaTime);
			}
		}

		private void PingCallback()
		{
			NetworkPacket packet = PacketFactory.BuildPingClient();
			_connection.Send(packet.SerializePacket());

			TaskScheduler.Schedule(PingCallback, TIME_BETWEEN_PINGS);
		}
	}
}