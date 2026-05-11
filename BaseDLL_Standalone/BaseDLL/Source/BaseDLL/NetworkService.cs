using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Events;
using Network.Messages.Handlers;
using Network.Packets;
using System;
using System.Collections.Generic;
using System.Net;

namespace Network.BaseDLL
{
	//Handles UDP Connection and multiplayer base infrastructure
	//Server authoritative paradigm
	public sealed class NetworkService : IService, ITickable, IReceiveData, IInitable, IDisposable
	{
		public bool IsPersistance => true;

		ServerManager ServerManager => ServiceProvider.Instance.GetService<ServerManager>();
		ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();
		PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		public bool IsServer = false;
		public long RandSeed = 0;

		private UdpConnection _connection;

		private const float MAX_TIMEOUT_SECONDS = 3000f; //in seconds

		public Dictionary<int, Client> Connections = new Dictionary<int, Client>();
		public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();

		private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers = new Dictionary<PacketType, IMessageHandler>()
		{
			{ PacketType.AddClient, new AddClientHandler() },
			{ PacketType.HandshakeClient, new HandShakeHandler() },
			{ PacketType.HandshakeServer, new HandShakeAcknowledgeHandler() },
			{ PacketType.Ping, new PingHandler() },
			{ PacketType.Pong, new PongHandler() },
			{ PacketType.MatchRequest, new MatchRequestHandler() },
			{ PacketType.DisconnectNotify, new DisconnectNotifyHandler() }
		};

		private List<Client> _clientsToRemove = new List<Client>();

		private NetworkPacket packetToRead;

		//TODO: Last ping for each client
		public DateTime lastPing;

		public void StartClient(IPAddress ip, int port, string name)
		{
			IsServer = false;
			_connection = new UdpConnection(ip, port, this);

			ServiceProvider.Instance.AddService<ClientManager>(new ClientManager());

			InitializeConnection();

			packetToRead = PacketFactory.BuildHandshakeClient(name);
			SendToServer(packetToRead);
		}

		public void StartServer(int port)
		{
			IsServer = true;
			_connection = new UdpConnection(port, this);

			RandSeed = DateTime.UtcNow.Millisecond;
			NetBananaConsole.Error(RandSeed.ToString());

			ServiceProvider.Instance.AddService<ServerManager>(new ServerManager());
			ServiceProvider.Instance.AddService<NetworkRandomRegistry>(new NetworkRandomRegistry());

			InitializeConnection();

			lastPing = DateTime.UtcNow;
		}

		private void InitializeConnection()
		{
			ServiceProvider.Instance.AddService<NetworkRandomRegistry>(new NetworkRandomRegistry());

			PacketHandler.Init();

			InitializeMetadataHandlers();
		}

		private void InitializeMetadataHandlers()
		{
			EventBus.Subscribe<ExecuteSimplePacketEvent>(ExecutePacket);
			EventBus.Subscribe<ExecuteSortablePacketEvent>(ExecutePacket);

			EventBus.Subscribe<ExecuteImportantPacketEvent>(ExecutePacket);
			EventBus.Subscribe<AcknowledgeImportantPacketEvent>(AcknowledgeImportantPacket);

			EventBus.Subscribe<ExecuteImportantSortablePacketEvent>(ExecutePacket);
			EventBus.Subscribe<SendAcknowledgeImportantSortablePacketEvent>(AcknowledgeImportantSortablePacket);

			EventBus.Subscribe<ExecuteCriticalPacketEvent>(ExecutePacket);
			EventBus.Subscribe<SendAcknowledgeCriticalPacketEvent>(AcknowledgeCriticalPacket);

			EventBus.Subscribe<SendAcknowledgeFirstCriticalPacketEvent>(AcknowledgeFirstCriticalPacket);
			EventBus.Subscribe<ExecuteFirstCriticalPacketEvent>(ExecuteFirstPacket);
		}

		public void Tick(float deltaTime)
		{
			// Flush the data in main thread
			if (_connection != null)
			{
				_connection.FlushReceiveData();
				CheckLatency(deltaTime);
				ServiceProvider.Instance.GetService<TaskerScheduler>().Tick(deltaTime);

				if (ServiceProvider.Instance.ContainsService<ServerManager>())
					ServerManager?.Tick(deltaTime);

				if (ServiceProvider.Instance.ContainsService<ClientManager>())
					ClientManager?.Tick(deltaTime);
			}
		}


		private void CheckLatency(float deltaTime)
		{
			foreach (Client client in Connections.Values)
			{
				Connections[client.id].UpdatePingElapsed(deltaTime);

				if (Connections[client.id].lastPingElapsed > MAX_TIMEOUT_SECONDS)
				{
					_clientsToRemove.Add(Connections[client.id]);
				}
			}

			for (int i = _clientsToRemove.Count - 1; i >= 0; i--)
			{
				//RemoveClient(_clientsToRemove[i].ipEndPoint, false);
				_clientsToRemove.RemoveAt(i);
			}
		}

		private void AcknowledgeFirstCriticalPacket(
			in SendAcknowledgeFirstCriticalPacketEvent acknowledgeFirstCriticalPacketEvent)
		{
			NetBananaConsole.Error(
				$"ACKNOWLEDGING PACKET OF TYPE {acknowledgeFirstCriticalPacketEvent.netPacket.packetType} WITH ID {acknowledgeFirstCriticalPacketEvent.netPacket.packetId}");

			NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(
				acknowledgeFirstCriticalPacketEvent.netPacket.packetType,
				acknowledgeFirstCriticalPacketEvent.netPacket.packetId,
				acknowledgeFirstCriticalPacketEvent.netPacket.clientId);

			if (IsServer)
				SendToConnection(netPacket, acknowledgeFirstCriticalPacketEvent.ipEndPoint);
			else
				SendToServer(netPacket);
		}

		private void AcknowledgeCriticalPacket(in SendAcknowledgeCriticalPacketEvent sendAcknowledgeCriticalPacketEvent)
		{
			NetBananaConsole.Error(
				$"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeCriticalPacketEvent.netPacket.packetType} WITH ID {sendAcknowledgeCriticalPacketEvent.netPacket.packetId}");

			NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(
				sendAcknowledgeCriticalPacketEvent.netPacket.packetType,
				sendAcknowledgeCriticalPacketEvent.netPacket.packetId,
				sendAcknowledgeCriticalPacketEvent.netPacket.clientId);

			SendToConnection(netPacket, Connections[sendAcknowledgeCriticalPacketEvent.netPacket.clientId].ipEndPoint);
		}

		private void AcknowledgeImportantSortablePacket(
			in SendAcknowledgeImportantSortablePacketEvent sendAcknowledgeImportantSortablePacketEvent)
		{
			NetBananaConsole.Error(
				$"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeImportantSortablePacketEvent.packetType} WITH ID {sendAcknowledgeImportantSortablePacketEvent.packetID}");

			NetworkPacket netPacket = PacketFactory.BuildImportantSortableAcknowledge(
				sendAcknowledgeImportantSortablePacketEvent.packetType,
				sendAcknowledgeImportantSortablePacketEvent.packetID,
				sendAcknowledgeImportantSortablePacketEvent.clientId);

			SendToConnection(netPacket, Connections[sendAcknowledgeImportantSortablePacketEvent.clientId].ipEndPoint);
		}


		private void AcknowledgeImportantPacket(in AcknowledgeImportantPacketEvent acknowledgeImportantPacketEvent)
		{
			NetworkPacket netPacket = PacketFactory.BuildImportantAcknowledge(
				acknowledgeImportantPacketEvent.packetType, acknowledgeImportantPacketEvent.packetID,
				acknowledgeImportantPacketEvent.clientId);

			SendToConnection(netPacket, Connections[acknowledgeImportantPacketEvent.clientId].ipEndPoint);

			NetBananaConsole.Error("ACKNOWLEDGE PACKET");
		}

		private void ExecutePacket(in ExecuteSimplePacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, Connections[packetEvent.netPacket.clientId].ipEndPoint);

			NetBananaConsole.Error("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteSortablePacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, Connections[packetEvent.netPacket.clientId].ipEndPoint);

			NetBananaConsole.Error("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteImportantPacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, Connections[packetEvent.netPacket.clientId].ipEndPoint);

			NetBananaConsole.Error("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteImportantSortablePacketEvent packetEvent)
		{
			NetBananaConsole.Error(
				$"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, Connections[packetEvent.netPacket.clientId].ipEndPoint);
		}

		private void ExecuteFirstPacket(in ExecuteFirstCriticalPacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType].Handle(message, packetEvent.IPEndPoint);

			NetBananaConsole.Error("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteCriticalPacketEvent packetEvent)
		{
			NetBananaConsole.Error(
				$"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, packetEvent.IPEndPoint);

			NetBananaConsole.Error("EXECUTED PACKET");
		}

		public void SendToConnection(NetworkPacket packet, IPEndPoint ip)
		{
			_connection.Send(packet.SerializePacket(), ip);
		}

		public void SendToServer(NetworkPacket packet)
		{
			_connection.Send(packet.SerializePacket());
		}

		public void Broadcast(NetworkPacket packet)
		{
			using (var iterator = Connections.GetEnumerator())
			{
				while (iterator.MoveNext())
				{
					SendToConnection(packet, iterator.Current.Value.ipEndPoint);
				}
			}
		}

		public void SimplePacket()
		{
			NetBananaConsole.Error("Sent!!");
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void SortablePacket()
		{
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void ImportantPacket()
		{
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void ImportantSortablePacket()
		{
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void CriticalPacket()
		{
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void CriticalEncryptedPacket()
		{
			PacketMetadata data;
			data = PacketMetadata.Simple;
			NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
				-1,
				BitConverter.GetBytes(2));

			if (!IsServer)
				SendToServer(packet);
			else
				SendToConnection(packet, Connections[0].ipEndPoint);
		}

		public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
		{
			packetToRead = NetworkPacket.DeserializePacket(data);

			if (packetToRead.packetType == PacketType.CorruptedMessage)
			{
				NetBananaConsole.Error("Corrupted packet received and declined.");
				return;
			}

			if (!Connections.ContainsKey(packetToRead.clientId))
			{
				PacketHandler.HandleFirstPacket(packetToRead, ipEndpoint);
			}
			else
			{
				PacketHandler.HandlePacket(packetToRead, ipEndpoint);
			}
		}

		public void AcknowledgeHandshake(IPEndPoint ip, int id)
		{
			NetworkPacket packet = PacketFactory.BuildHandshakeServer(ServerManager.Clients, id, RandSeed);
			SendToConnection(packet, ip);
		}

		public void RemoveClient(IPEndPoint ip, bool voluntarily = true)
		{
			if (IsServer)
			{
				if (_ipToId.ContainsKey(ip))
				{
					int id = _ipToId[ip];
					_ipToId.Remove(ip);
					Connections.Remove(id);

					//var gameObject = _idToObj[id];

					//Destroy(gameObject);

					NetBananaConsole.Error($"REMOVED CLIENT BY DISCONNECTION. WAS IT VOLUNTARILY? {voluntarily}");
				}
			}
			else
			{
				_ipToId.Clear();
				Connections.Clear();
				_connection?.Close();
				_connection = null;
			}
		}

		public void Init()
		{
			ServiceProvider.Instance.AddService<TaskerScheduler>(new TaskerScheduler());
			ServiceProvider.Instance.AddService<EventBus>(new EventBus());
			ServiceProvider.Instance.AddService<PacketFactory>(new PacketFactory());
		}

		public void LateInit()
		{
		}

		public void Dispose()
		{
			SendDisconnectNotify();

			_ipToId.Clear();
			Connections.Clear();
			_connection?.Close();
			_connection = null;
		}

		private void SendDisconnectNotify()
		{
			if (_connection != null)
			{
				if (!IsServer)
				{
					int MyID = ClientManager.MyID;
					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.DisconnectNotify,
						PacketMetadata.Simple, 0,
						MyID, Array.Empty<byte>());

					SendToServer(packet);
				}
				else
				{
					int MyID = 0;

					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.DisconnectNotify,
						PacketMetadata.Critical, 0,
						MyID, Array.Empty<byte>());

					Broadcast(packet);
				}
			}
		}
	}
}