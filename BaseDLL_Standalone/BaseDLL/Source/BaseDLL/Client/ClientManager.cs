using ianco99.ToolBox.DataFlow;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Scheduling;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using NetBanana.BaseDLL;
using NetBanana.Packets;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using NetBanana.Security;

namespace NetBanana
{
	public sealed class ClientManager : IService, ITickable
	{
		public bool IsPersistance => true;

		public bool initialized = false;
		public Action<byte[], IPEndPoint> OnReceiveEvent;
		private const string ElseConnectionMessageData = "Client connection";
		private const string OwnConnectionMessageData = "Your connection";

		private const float TIME_BETWEEN_PINGS = 1f;
		private const float PING_TIMEOUT_SECONDS = 3f;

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

			NetworkService.Connections[-1] = new Client(-1, "Server");
			NetworkService.Connections[clientId] = new Client(clientId, clientName);

			// Pass 'false' for isServer
			NetworkRandomRegistry.SetSeed(randSeed, -1, false);
			NetworkRandomRegistry.SetSeed(randSeed, clientId, false);

			PingCallback();
		}

		public void AddClientToList(int clientId, string clientName)
		{
			if (!_clientNames.ContainsKey(clientId))
			{
				_clientNames.Add(clientId, clientName);
			}
		}

		public void ClearKnownClients()
		{
			_clientNames.Clear();
		}

		public bool TryGetOtherClientId(out int otherClientId)
		{
			foreach (int id in _clientNames.Keys)
			{
				if (id == MyID)
					continue;

				otherClientId = id;
				return true;
			}

			otherClientId = -1;
			return false;
		}

		public void SendToServer(NetworkPacket netPacket)
		{
			PacketHandler.RegisterPacketToSend(netPacket);

			_connection.Send(netPacket.SerializePacket());
		}

		private void PingCallback()
		{
			NetworkPacket packet = PacketFactory.BuildPingClient(MyID);
			NetworkService.SendToServer(packet);

			TaskerScheduler.Schedule(PingCallback, TIME_BETWEEN_PINGS);
		}

		public void Tick(float deltaTime)
		{
			if (!NetworkService.Connections.TryGetValue(-1, out Client serverConnection))
				return;

			if (serverConnection.lastPingElapsed > PING_TIMEOUT_SECONDS)
			{
				NetBananaConsole.Error("Client: No message from server for 3s, disconnecting.");
				NetworkService.RemoveClient(null, false);
			}
		}
	}
}