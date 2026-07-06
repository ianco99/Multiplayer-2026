using System;
using System.Collections.Generic;
using System.Net;
using System.Numerics;
using System.Text;
using BaseDLL.Source.BaseDLL.Messages;
using ianco99.ToolBox.Pool;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Logs;
using NetBanana.Messages;
using NetBanana.Messages.FundamentalTypes;
using NetBanana.Packets;
using NetBanana.Reflection;

namespace NetBanana.Packets
{
	internal sealed class PacketFactory : IService
	{
        NetworkService NetworkService => ServiceProvider.Instance.GetService< NetworkService>();

        public bool IsPersistance { get; }

		private ConcurrentPool _packetPool = new ConcurrentPool();
		private Dictionary<PacketType, uint> _nextPacketId = new Dictionary<PacketType, uint>();

		private Dictionary<Type, NetReplicate> _netReplicates = new Dictionary<Type, NetReplicate>()
		{
			{ typeof(sbyte), new NetReplicateSByte() },
			{ typeof(byte), new NetReplicateByte() },
			{ typeof(short), new NetReplicateShort() },
			{ typeof(ushort), new NetReplicateUShort() },
			{ typeof(int), new NetReplicateInt() },
			{ typeof(uint), new NetReplicateUInt() },
			{ typeof(long), new NetReplicateLong() },
			{ typeof(ulong), new NetReplicateULong() },
			{ typeof(float), new NetReplicateFloat() },
			{ typeof(double), new NetReplicateDouble() },
			{ typeof(decimal), new NetReplicateDecimal() },
			{ typeof(bool), new NetReplicateBool() },
			{ typeof(char), new NetReplicateChar() },
			{ typeof(string), new NetReplicateString() },
		};

        private uint NextIdFor(PacketType packetType)
		{
			if (!_nextPacketId.ContainsKey(packetType))
			{
				_nextPacketId[packetType] = 0;
			}
			uint id = _nextPacketId[packetType];
			_nextPacketId[packetType] = id + 1;
			return id;
		}

		public NetworkPacket GetPacket(params object[] args)
		{
			return _packetPool.Get<NetworkPacket>(args);
		}

		public NetworkPacket GetCustomPacket(PacketType packetType,
			PacketMetadata packetMetadata, int clientId,
			byte[] payload)
		{
			return _packetPool.Get<NetworkPacket>(packetType, packetMetadata, NextIdFor(packetType), clientId,
				payload);
		}

		public NetworkPacket BuildHandshakeClient(string clientName)
		{
			byte[] nameData = Encoding.UTF8.GetBytes(clientName);

			return _packetPool.Get<NetworkPacket>(PacketType.HandshakeClient, PacketMetadata.Critical,
				NextIdFor(PacketType.HandshakeClient),
				-1, nameData);
		}

		public NetworkPacket BuildHandshakeServer(Dictionary<int, Client> clients, int acknowledgeId, long randSeed)
		{
			byte[] payload = NetHandshakeAcknowledge.Serialize(clients, acknowledgeId, randSeed);
			return _packetPool.Get<NetworkPacket>(PacketType.HandshakeServer, PacketMetadata.Critical,
				NextIdFor(PacketType.HandshakeServer), -1,
				payload);
		}

		public NetworkPacket BuildPingClient()
		{
			return _packetPool.Get<NetworkPacket>(PacketType.Ping, PacketMetadata.Important, NextIdFor(PacketType.Ping), 0,
				Array.Empty<byte>());
		}

		public NetworkPacket BuildImportantAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeImportant, packetId, clientId,
				BitConverter.GetBytes(packetType.Value));
		}

		public NetworkPacket BuildImportantSortableAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeImportantSortable, packetId,
				clientId,
				BitConverter.GetBytes(packetType.Value));
		}

		public NetworkPacket BuildCriticalAcknowledge(PacketType packetType, uint packetId, int clientId)
		{
			return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeCritical, packetId, clientId,
				BitConverter.GetBytes(packetType.Value));
		}

		public NetworkPacket BuildMatchRequest(string name, int trackId)
		{
			byte[] payload = new NetMatchRequest(name, trackId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchRequest, PacketMetadata.Critical, NextIdFor(PacketType.MatchRequest), -1, payload);
		}

		public NetworkPacket BuildMatchFound(string ip, int port)
		{
			byte[] payload = new NetMatchFound(ip, port).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchFound, PacketMetadata.Critical, NextIdFor(PacketType.MatchFound), -1, payload);
		}

		public NetworkPacket BuildServerRedirect(IPAddress address, int port, int clientId)
		{
			byte[] payload = new NetServerRedirect(address.GetAddressBytes(), port).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.ServerRedirect,
				PacketMetadata.Critical,
				NextIdFor(PacketType.ServerRedirect),
				clientId,
				payload);
		}

		public NetworkPacket BuildMatchRequestRejected(string reason, int clientId)
		{
			byte[] payload = new NetMatchRequestRejected(reason).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.MatchRequestRejected,
				PacketMetadata.Critical,
				NextIdFor(PacketType.MatchRequestRejected),
				clientId,
				payload);
		}

		public NetworkPacket BuildGameplayTest(PacketMetadata metadata, int senderClientId, string text, int destinationClientId)
		{
			byte[] payload = new NetGameplayTest(senderClientId, text).Serialize();
			return _packetPool.Get<NetworkPacket>(
				PacketType.GameplayTest,
				metadata,
				NextIdFor(PacketType.GameplayTest),
				destinationClientId,
				payload);
		}

		public NetworkPacket BuildSpawnRequest(int senderId, int typeId, int ownerId, Vector3 spawnPosition, Quaternion spawnRotation)
		{
			byte[] payload = new NetSpawnRequest(typeId,ownerId, spawnPosition, spawnRotation).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.SpawnRequest, PacketMetadata.Critical,
				NextIdFor(PacketType.SpawnRequest), senderId, payload);
		}

		public NetworkPacket BuildSpawnApproval(int typeId, int ownerClientId, uint entityInstanceId, Vector3 spawnPosition, Quaternion spawnRotation)
		{
			byte[] payload = new NetSpawnApproval(typeId, ownerClientId, entityInstanceId, spawnPosition, spawnRotation).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.SpawnApproval, PacketMetadata.Important,
				NextIdFor(PacketType.SpawnApproval), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildDespawnRequest(int networkId, int clientId)
		{
			byte[] payload = new NetDespawnRequest(networkId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.DespawnRequest, PacketMetadata.Critical,
				NextIdFor(PacketType.DespawnRequest), clientId, payload);
		}

		public NetworkPacket BuildDespawn(int networkId, int recipientClientId)
		{
			byte[] payload = new NetDespawn(networkId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.Despawn, PacketMetadata.Critical,
				NextIdFor(PacketType.Despawn), recipientClientId, payload);
		}

		public NetworkPacket BuildRPCInvoke(List<int> path, int rpcId, PacketMetadata metadata)
		{
			byte[] payload = new NetRPCInvoke(path, rpcId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.RPCInvoke, metadata,
				NextIdFor(PacketType.RPCInvoke), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildReplicate(List<int> path, object newValue, Type valueType, PacketMetadata metadata)
		{
			NetBananaConsole.Error("1");
			_netReplicates.TryGetValue(valueType, out NetReplicate replicate);
			NetBananaConsole.Error("2");

			replicate.SetReplicateData(path, newValue);
			NetBananaConsole.Error("3");

			byte[] payload = replicate.Serialize();
			NetBananaConsole.Error("4");
			return _packetPool.Get<NetworkPacket>(replicate.GetReplicationType(), metadata,
				NextIdFor(replicate.GetReplicationType()), NetworkService.MyClientId, payload);
        }
	}
}