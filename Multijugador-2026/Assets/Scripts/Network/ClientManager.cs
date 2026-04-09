using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Messages.Handlers;
using Network.packets;
using Network.Packets;
using UnityEngine;

namespace Network
{
	internal sealed class ClientManager : MonoBehaviourSingleton<ClientManager>, IReceiveData
	{
		[SerializeField] private GameObject playerObject;
		public bool initialized = false;
		public Action<byte[], IPEndPoint> OnReceiveEvent;
		private const string ElseConnectionMessageData = "Client connection";
		private const string OwnConnectionMessageData = "Your connection";

		private const float TIME_BETWEEN_PINGS = 1000;
		
		private readonly byte[] _connectionMessage = Encoding.UTF8.GetBytes("Client connection");
		private readonly Dictionary<int, GameObject> _idToObj = new Dictionary<int, GameObject>();

		private Dictionary<int, Client> _clients = new Dictionary<int, Client>();

		private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
			new Dictionary<PacketType, IMessageHandler>();

		private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
			new Dictionary<PacketMetadata, IMetadataHandler>();

		private int MyID = -1;
		private string MyName = null;
		public IPAddress IPAddress { get; private set; }
		public DateTime lastPong;

		public int port { get; private set; }

		private UdpConnection _connection;

		TaskScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskScheduler>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();

		private NetworkPacket packetToRead;
		
		public void StartClient(IPAddress ip, int port)
		{
			this.port = port;
			this.IPAddress = ip;

			_connection = new UdpConnection(ip, port, this);
			initialized = true;

			//Message Handlers
			_messageHandlers.Add(PacketType.HandshakeServer,
				new HandShakeAcknowledgeHandler(ref _clients, SetClientData));
			_messageHandlers.Add(PacketType.AddClient, new AddClientHandler());
			_messageHandlers.Add(PacketType.Pong, new PongHandler());

			//Metadata Handlers
			_metadataHandlers.Add(PacketMetadata.Critical, new CriticalPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Important, new ImportantPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Sortable, new SortablePacketHandler(ref _clients));
			_metadataHandlers.Add(PacketMetadata.Simple, new SimplePacketHandler());
			_metadataHandlers.Add(PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler());

			EventBus.Subscribe<AcceptCriticalPacketEvent>(ExecutePacket);
			
			lastPong = DateTime.UtcNow;

			TaskScheduler.Schedule(PingCallback, TIME_BETWEEN_PINGS);
		}

		private void SetClientData(int clientId, string clientName)
		{
			MyID = clientId;
			MyName = clientName;
		}

		private void ExecutePacket(in AcceptCriticalPacketEvent callback)
		{
			IMessage message = PacketHandler.GetMessage(callback.netPacket.packetType, callback.netPacket.payload);

			message.LogData();
        
			_messageHandlers[callback.netPacket.packetType].Handle(message);
		}

		public void OnReceiveData(byte[] data, IPEndPoint ipEndpoint)
		{
			HandleReceivedData(data, ipEndpoint);

			if (OnReceiveEvent != null)
				OnReceiveEvent.Invoke(data, ipEndpoint);
		}

		public void HandleReceivedData(byte[] data, IPEndPoint ip)
		{
			packetToRead = NetworkPacket.DeserializePacket(data);

			PacketHandler.HandlePacket(data);
		}


		public void SendToServer(NetworkPacket netPacket)
		{
			PacketHandler.RegisterPacketToSend(netPacket);
			
			_connection.Send(netPacket.SerializePacket());
		}

		public void SendFirstToServer(string clientName)
		{
			NetworkPacket packet = PacketFactory.BuildHandshakeClient(MyID, clientName);

			_connection.Send(packet.SerializePacket());
		}

		void Update()
		{
			// Flush the data in main thread
			if (_connection != null)
			{
				_connection.FlushReceiveData();

				PacketMetadata data;
				if (Input.GetKeyDown(KeyCode.Alpha1))
				{
					Debug.Log("te creo");
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 0,
						MyID,
						new byte[0], 0, 0);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha2))
				{
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 1, MyID,
						new byte[0], 0, 0);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha3))
				{
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 2, MyID,
						new byte[0], 0, 0);
					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha4))
				{
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(isPacketEncrypted: false, PacketType.Ping,
						data,
						packetId: 3, MyID, new byte[0], 0, 0);


					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha5))
				{
					data = PacketMetadata.Sortable;
					NetworkPacket packet =
						PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 10, MyID, new byte[0], 0, 0);
					SendToServer(packet);
				}

				ServiceProvider.Instance.GetService<TaskScheduler>().Tick(Time.deltaTime);
			}
		}

		private void PingCallback()
		{
			NetPing netPing = new NetPing(DateTime.UtcNow.ToBinary());
			_connection.Send(netPing.Serialize());

			TaskScheduler.Schedule(PingCallback, TIME_BETWEEN_PINGS);
		}

		private void SendDisconnectNotify()
		{
			NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.DisconnectNotify, PacketMetadata.Critical, 0,
				MyID, Array.Empty<byte>(), 0, 0);

			_connection.Send(packet.SerializePacket());
		}

		private void OnDestroy()
		{
			if (_connection != null)
			{
				SendDisconnectNotify();
				_connection?.Close();
			}
		}
	}
}