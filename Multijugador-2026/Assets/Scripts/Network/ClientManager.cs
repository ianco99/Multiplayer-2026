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

		private readonly Dictionary<PacketType, IMessageHandler> _messageHandlers =
			new Dictionary<PacketType, IMessageHandler>();

		private readonly Dictionary<PacketMetadata, IMetadataHandler> _metadataHandlers =
			new Dictionary<PacketMetadata, IMetadataHandler>();

		public int MyID = -1;
		private string MyName = null;
		public IPAddress IPAddress { get; private set; }
		public DateTime lastPong;

		public int port { get; private set; }

		private UdpConnection _connection;

		TaskScheduler TaskScheduler => ServiceProvider.Instance.GetService<TaskScheduler>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		PacketFactory PacketFactory => ServiceProvider.Instance.GetService<PacketFactory>();

		private NetworkPacket packetToRead;
		
		public void SetClientData(int clientId, string clientName)
		{
			MyID = clientId;
			MyName = clientName;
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

				PacketMetadata data;
				if (Input.GetKeyDown(KeyCode.Alpha1))
				{
					Debug.Log("te creo");
					data = PacketMetadata.Critical;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 0,
						MyID,
						new byte[0]);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha2))
				{
					data = PacketMetadata.Critical;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 1, MyID,
						new byte[0]);

					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha3))
				{
					data = PacketMetadata.Critical;
					NetworkPacket packet = PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 2, MyID,
						new byte[0]);
					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha4))
				{
					data = PacketMetadata.ImportantSortable;
					NetworkPacket packet = PacketFactory.GetCustomPacket(isPacketEncrypted: false, PacketType.Ping,
						data,
						packetId: 3, MyID, new byte[0]);
					
					SendToServer(packet);
				}

				if (Input.GetKeyDown(KeyCode.Alpha5))
				{
					data = PacketMetadata.Sortable;
					NetworkPacket packet =
						PacketFactory.GetCustomPacket(false, PacketType.Ping, data, 10, MyID, new byte[0]);
					SendToServer(packet);
				}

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