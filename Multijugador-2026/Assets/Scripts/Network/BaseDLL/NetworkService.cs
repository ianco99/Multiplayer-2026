using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Messages.Handlers;
using Network.Packets;
using UnityEngine;

namespace Network.BaseDLL
{
	//Handles UDP Connection and multiplayer base infrastructure
	//Server authoritative paradigm
	public sealed class NetworkService : IService, ITickable, IReceiveData, IInitable, IDisposable
	{
		public bool IsPersistance => true;

		PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		ClientManager ClientManager => ServiceProvider.Instance.GetService<ClientManager>();

		public bool isServer = false;

		private UdpConnection _connection;

		private const float MAX_TIMEOUT_SECONDS = 3000f; //in seconds

		public Dictionary<int, Client> _connections = new Dictionary<int, Client>();
		public readonly Dictionary<IPEndPoint, int> _ipToId = new Dictionary<IPEndPoint, int>();
		private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

		private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
			new Dictionary<PacketType, IMessageHandler>();

		private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
			new Dictionary<PacketMetadata, IMetadataHandler>();

		private List<Client> _clientsToRemove = new List<Client>();

		private NetworkPacket packetToRead;
		private int _clientId = 0; // This id should be generated during first handshake


		//TODO: Last ping for each client
		public DateTime lastPing;

		public void StartClient(IPAddress ip, int port, string name)
		{
			isServer = false;
			_connection = new UdpConnection(ip, port, this);

			ServiceProvider.Instance.AddService<ClientManager>(new ClientManager());

			InitializeConnection();

			packetToRead = PacketFactory.BuildHandshakeClient(name);
			SendToServer(packetToRead);
		}

		public void StartServer(int port)
		{
			isServer = true;
			_connection = new UdpConnection(port, this);

			ServiceProvider.Instance.AddService<ServerManager>(new ServerManager());

			InitializeConnection();

			lastPing = DateTime.UtcNow;
		}

		private void InitializeConnection()
		{
			InitializeMessageHandlers();

			InitializeMetadataHandlers();
		}

		private void InitializeMessageHandlers()
		{
			//Server
			_messageHandlers.Add(PacketType.HandshakeClient, new HandShakeHandler());
			_messageHandlers.Add(PacketType.Ping, new PingHandler());
			_messageHandlers.Add(PacketType.DisconnectNotify, new DisconnectNotifyHandler());

			//Client
			_messageHandlers.Add(PacketType.HandshakeServer,
				new HandShakeAcknowledgeHandler(ref _connections));
			_messageHandlers.Add(PacketType.AddClient, new AddClientHandler());
			_messageHandlers.Add(PacketType.Pong, new PongHandler());
		}

		private void InitializeMetadataHandlers()
		{
			_metadataHandlers.Add(PacketMetadata.Critical, new CriticalPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Important, new ImportantPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Sortable, new SortablePacketHandler(ref _connections));
			_metadataHandlers.Add(PacketMetadata.Simple, new SimplePacketHandler());
			_metadataHandlers.Add(PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler());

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
				CheckLatency();
				ServiceProvider.Instance.GetService<TaskScheduler>().Tick(Time.deltaTime);
				
				PacketMetadata data;
				if (Input.GetKeyDown(KeyCode.Alpha1))
				{
					data = PacketMetadata.CriticalEncrypted;
					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 0,
						ClientManager.MyID,
						new byte[0]);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha2))
				{
					data = PacketMetadata.CriticalEncrypted;
					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 1, ClientManager.MyID,
						new byte[0]);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha3))
				{
					data = PacketMetadata.Critical;
					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping, data, 2, ClientManager.MyID,
						new byte[0]);
					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha4))
				{
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(PacketType.Ping,
						data,
						packetId: 3, ClientManager.MyID, new byte[0]);
					
					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha5))
				{
					data = PacketMetadata.Sortable;
					NetworkPacket packet =
						PacketFactory.GetCustomPacket(PacketType.Ping, data, 10, ClientManager.MyID, new byte[0]);
					SendToServer(packet);
				}
			}
		}


		private void CheckLatency()
		{
			foreach (Client client in _connections.Values)
			{
				_connections[client.id].UpdatePingElapsed(Time.deltaTime);

				if (_connections[client.id].lastPingElapsed > MAX_TIMEOUT_SECONDS)
				{
					_clientsToRemove.Add(_connections[client.id]);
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
			Debug.Log(
				$"ACKNOWLEDGING PACKET OF TYPE {acknowledgeFirstCriticalPacketEvent.netPacket.packetType} WITH ID {acknowledgeFirstCriticalPacketEvent.netPacket.packetId}");

			NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(
				acknowledgeFirstCriticalPacketEvent.netPacket.packetType,
				acknowledgeFirstCriticalPacketEvent.netPacket.packetId,
				acknowledgeFirstCriticalPacketEvent.netPacket.clientId);

			if (isServer)
				SendToConnection(netPacket, acknowledgeFirstCriticalPacketEvent.ipEndPoint);
			else
				SendToServer(netPacket);
		}

		private void AcknowledgeCriticalPacket(in SendAcknowledgeCriticalPacketEvent sendAcknowledgeCriticalPacketEvent)
		{
			Debug.Log(
				$"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeCriticalPacketEvent.netPacket.packetType} WITH ID {sendAcknowledgeCriticalPacketEvent.netPacket.packetId}");

			NetworkPacket netPacket = PacketFactory.BuildCriticalAcknowledge(sendAcknowledgeCriticalPacketEvent.netPacket.packetType,
				sendAcknowledgeCriticalPacketEvent.netPacket.packetId, sendAcknowledgeCriticalPacketEvent.netPacket.clientId);

			SendToConnection(netPacket, _connections[sendAcknowledgeCriticalPacketEvent.netPacket.clientId].ipEndPoint);
		}

		private void AcknowledgeImportantSortablePacket(
			in SendAcknowledgeImportantSortablePacketEvent sendAcknowledgeImportantSortablePacketEvent)
		{
			Debug.Log(
				$"ACKNOWLEDGING PACKET OF TYPE {sendAcknowledgeImportantSortablePacketEvent.packetType} WITH ID {sendAcknowledgeImportantSortablePacketEvent.packetID}");

			NetworkPacket netPacket = PacketFactory.BuildImportantSortableAcknowledge(
				sendAcknowledgeImportantSortablePacketEvent.packetType, sendAcknowledgeImportantSortablePacketEvent.packetID,
				sendAcknowledgeImportantSortablePacketEvent.clientId);

			SendToConnection(netPacket, _connections[sendAcknowledgeImportantSortablePacketEvent.clientId].ipEndPoint);
		}


		private void AcknowledgeImportantPacket(in AcknowledgeImportantPacketEvent acknowledgeImportantPacketEvent)
		{
			NetworkPacket netPacket = PacketFactory.BuildImportantAcknowledge(
				acknowledgeImportantPacketEvent.packetType, acknowledgeImportantPacketEvent.packetID,
				acknowledgeImportantPacketEvent.clientId);

			SendToConnection(netPacket, _connections[acknowledgeImportantPacketEvent.clientId].ipEndPoint);

			Debug.Log("ACKNOWLEDGE PACKET");
		}

		private void ExecutePacket(in ExecuteSimplePacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, _connections[packetEvent.netPacket.clientId].ipEndPoint);

			Debug.Log("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteSortablePacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, _connections[packetEvent.netPacket.clientId].ipEndPoint);

			Debug.Log("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteImportantPacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, _connections[packetEvent.netPacket.clientId].ipEndPoint);

			Debug.Log("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteImportantSortablePacketEvent packetEvent)
		{
			Debug.Log(
				$"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, _connections[packetEvent.netPacket.clientId].ipEndPoint);
		}

		private void ExecuteFirstPacket(in ExecuteFirstCriticalPacketEvent packetEvent)
		{
			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType].Handle(message, packetEvent.IPEndPoint);

			Debug.Log("EXECUTED PACKET");
		}

		private void ExecutePacket(in ExecuteCriticalPacketEvent packetEvent)
		{
			Debug.Log(
				$"EXECUTING PACKET OF TYPE {packetEvent.netPacket.packetType} WITH ID {packetEvent.netPacket.packetId}");

			IMessage message =
				PacketHandler.GetMessage(packetEvent.netPacket.packetType, packetEvent.netPacket.payload);

			message.LogData();

			_messageHandlers[packetEvent.netPacket.packetType]
				.Handle(message, _connections[packetEvent.netPacket.clientId].ipEndPoint);

			Debug.Log("EXECUTED PACKET");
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
			using (var iterator = _connections.GetEnumerator())
			{
				while (iterator.MoveNext())
				{
					SendToConnection(packet, iterator.Current.Value.ipEndPoint);
				}
			}
		}

		public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
		{
			packetToRead = NetworkPacket.DeserializePacket(data);

			if (!_connections.ContainsKey(packetToRead.clientId))
			{
				PacketHandler.HandleFirstPacket(packetToRead, ipEndpoint);
			}
			else
			{
				PacketHandler.HandlePacket(packetToRead);
			}
		}

		public void AddClient(string clientName, IPEndPoint ip)
		{
			if (!_ipToId.ContainsKey(ip))
			{
				Debug.Log("Adding client: " + clientName);

				int id = _clientId;
				_ipToId.Add(ip, _clientId);

				_connections.Add(_clientId, new Client(ip, id, Time.realtimeSinceStartup, clientName));

				_clientId++;

				AcknowledgeHandshake(ip, id);

				//GameObject go = Instantiate(playerObject, null);
				//go.transform.position = Vector3.zero;
				//_idToObj.Add(id, go);

				Debug.Log($"CLIENT LIST:");

				foreach (Client client in _connections.Values)
				{
					Debug.Log($"{client.id} , {client.name}");
				}
			}
		}

		private void AcknowledgeHandshake(IPEndPoint ip, int id)
		{
			NetworkPacket packet = PacketFactory.BuildHandshakeServer(_connections, id);
			SendToConnection(packet, ip);
		}

		public void RemoveClient(IPEndPoint ip, bool voluntarily = true)
		{
			if (isServer)
			{
				if (_ipToId.ContainsKey(ip))
				{
					int id = _ipToId[ip];
					_ipToId.Remove(ip);
					_connections.Remove(id);

					//var gameObject = _idToObj[id];

					//Destroy(gameObject);

					_idToObj.Remove(id);

					Debug.LogWarning($"REMOVED CLIENT BY DISCONNECTION. WAS IT VOLUNTARILY? {voluntarily}");
				}
			}
			else
			{
				_ipToId.Clear();
				_idToObj.Clear();
				_connections.Clear();
				_connection?.Close();
				_connection = null;	
			}
		}

		public void Init()
		{
			ServiceProvider.Instance.AddService<TaskScheduler>(new TaskScheduler());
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
			_idToObj.Clear();
			_connections.Clear();
			_connection?.Close();
			_connection = null;
		}

		private void SendDisconnectNotify()
		{
			if (_connection != null)
			{
				if (!isServer)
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