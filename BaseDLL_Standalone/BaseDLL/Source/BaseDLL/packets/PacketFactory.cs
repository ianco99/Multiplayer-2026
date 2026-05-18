using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using ianco99.ToolBox.Pool;
using ianco99.ToolBox.Services;
using Network.BaseDLL;
using Network.Messages;
using Network.Packets;

namespace Network.Packets
{
	internal sealed class PacketFactory : IService
	{
		public bool IsPersistance { get; }

		private ConcurrentPool _packetPool = new ConcurrentPool();

		public NetworkPacket GetPacket(params object[] args)
		{
			return _packetPool.Get<NetworkPacket>(args);
		}

		public NetworkPacket GetCustomPacket(PacketType packetType,
			PacketMetadata packetMetadata, uint packetId, int clientId,
			byte[] payload)
		{
			return _packetPool.Get<NetworkPacket>(packetType, packetMetadata, packetId, clientId,
				payload);
		}

		public NetworkPacket BuildHandshakeClient(string clientName)
		{
			byte[] nameData = Encoding.UTF8.GetBytes(clientName);

			return _packetPool.Get<NetworkPacket>(PacketType.HandshakeClient, PacketMetadata.Critical,
				default(uint),
				-1, nameData);
		}

		public NetworkPacket BuildHandshakeServer(Dictionary<int, Client> clients, int acknowledgeId, long randSeed)
		{
			byte[] payload = NetHandshakeAcknowledge.Serialize(clients, acknowledgeId, randSeed);
			return _packetPool.Get<NetworkPacket>(PacketType.HandshakeServer, PacketMetadata.Critical,
				default(uint), -1,
				payload);
		}

		public NetworkPacket BuildPingClient()
		{
			return _packetPool.Get<NetworkPacket>(PacketType.Ping, PacketMetadata.Important, 0, 0,
				Array.Empty<byte>());
		}

		public NetworkPacket BuildImportantAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeImportant, packetId, clientId,
				BitConverter.GetBytes((int)packetType));
		}

		public NetworkPacket BuildImportantSortableAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeImportantSortable, packetId,
				clientId,
				BitConverter.GetBytes((int)packetType));
		}

		public NetworkPacket BuildCriticalAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeCritical, packetId, clientId,
				BitConverter.GetBytes((int)packetType));
		}

		public NetworkPacket BuildMatchRequest(string name, int trackId)
		{
			byte[] payload = new NetMatchRequest(name, trackId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchRequest, PacketMetadata.Critical, (uint)0, (int)-1, payload);
		}

		public NetworkPacket BuildMatchFound(string ip, int port)
		{
			byte[] payload = new NetMatchFound(ip, port).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchFound, PacketMetadata.Critical, 0, -1, payload);
		}

		public NetworkPacket BuildServerRedirect(IPAddress address, int port, int clientId)
		{
			byte[] payload = new NetServerRedirect(address.GetAddressBytes(), port).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.ServerRedirect,
				PacketMetadata.Critical,
				(uint)0,
				clientId,
				payload);
		}

		public NetworkPacket BuildMatchRequestRejected(string reason, int clientId)
		{
			byte[] payload = new NetMatchRequestRejected(reason).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.MatchRequestRejected,
				PacketMetadata.Critical,
				(uint)0,
				clientId,
				payload);
		}

		private uint _nextGameplayTestPacketId = 0;

		public NetworkPacket BuildGameplayTest(PacketMetadata metadata, int senderClientId, string text, int destinationClientId)
		{
			byte[] payload = new NetGameplayTest(senderClientId, text).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.GameplayTest,
				metadata,
				_nextGameplayTestPacketId++,
				destinationClientId,
				payload);
		}

		private void GenerateRandomNumber(PacketType packetType, uint packetId, int clientId)
		{
		}
	}
}