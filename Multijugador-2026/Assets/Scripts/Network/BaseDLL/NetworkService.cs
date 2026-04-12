using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Messages.Handlers;
using Network.Packets;

namespace Network.BaseDLL
{
	//Handles UDP Connection and multiplayer base infrastructure
	//Server authortitative paradigm
	public sealed class NetworkService : IService
	{
		public bool IsPersistance => true;

		public bool isServer = false;

		private UdpConnection _connection;
		
		private Dictionary<int, Client> _clients = new Dictionary<int, Client>();
		
		private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
			new Dictionary<PacketType, IMessageHandler>();

		private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
			new Dictionary<PacketMetadata, IMetadataHandler>();
		
		//TODO: Last ping for each client
		public DateTime lastPing;
		
		public void StartClient(IPAddress ip, int port)
		{
			isServer = false;
			_connection = new UdpConnection(ip, port);

			InitializeConnection();
		}

		public void StartServer(int port)
		{
			isServer = true;
			_connection = new UdpConnection(port);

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
				new HandShakeAcknowledgeHandler(ref _clients));
			_messageHandlers.Add(PacketType.AddClient, new AddClientHandler());
			_messageHandlers.Add(PacketType.Pong, new PongHandler());
		}

		private void InitializeMetadataHandlers()
		{
			_metadataHandlers.Add(PacketMetadata.Critical, new CriticalPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Important, new ImportantPacketHandler());
			_metadataHandlers.Add(PacketMetadata.Sortable, new SortablePacketHandler(ref _clients));
			_metadataHandlers.Add(PacketMetadata.Simple, new SimplePacketHandler());
			_metadataHandlers.Add(PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler());
			
			EventBus.Subscribe<AcceptSimplePacketEvent>(ExecutePacket);
			EventBus.Subscribe<AcceptSortablePacketEvent>(ExecutePacket);

			EventBus.Subscribe<ExecuteImportantPacketEvent>(ExecutePacket);
			EventBus.Subscribe<AcknowledgeImportantPacketEvent>(AcknowledgeImportantPacket);
        
			EventBus.Subscribe<ExecuteImportantSortablePacketEvent>(ExecutePacket);
			EventBus.Subscribe<AcknowledgeImportantSortablePacketEvent>(AcknowledgeImportantSortablePacket);
        
			EventBus.Subscribe<ExecuteCriticalPacketEvent>(ExecutePacket);
			EventBus.Subscribe<AcknowledgeCriticalPacketEvent>(AcknowledgeCriticalPacket);
        
			EventBus.Subscribe<AcknowledgeFirstCriticalPacketEvent>(AcknowledgeFirstCriticalPacket);
			EventBus.Subscribe<ExecuteFirstCriticalPacketEvent>(ExecuteFirstPacket);
		}
	}
}