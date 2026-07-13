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
using NetBanana.Messages.ArchitecturalTypes;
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

		public NetworkPacket BuildPingClient(int clientId)
		{
			byte[] payload = new NetPing(DateTime.UtcNow.Ticks).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.Ping, PacketMetadata.Simple, NextIdFor(PacketType.Ping), clientId,
				payload);
		}

		public NetworkPacket BuildPong(int clientId)
		{
			byte[] payload = new NetPong(DateTime.UtcNow.Ticks).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.Pong, PacketMetadata.Simple, NextIdFor(PacketType.Pong), clientId,
				payload);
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

		public NetworkPacket BuildGameStart()
		{
			byte[] payload = new byte[0];
			return _packetPool.Get<NetworkPacket>(PacketType.GameStart, PacketMetadata.Critical, NextIdFor(PacketType.GameStart), -1, payload);
		}

		public NetworkPacket BuildMatchRequest(string name, int trackId, NetworkAuthorityMode mode)
		{
			byte[] payload = new NetMatchRequest(name, trackId, mode).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchRequest, PacketMetadata.Critical, NextIdFor(PacketType.MatchRequest), -1, payload);
		}

		public NetworkPacket BuildMouseGridInput(int mouseButton, int mouseX, int mouseY)
		{
			byte[] payload = new NetMouseGridInput(mouseButton, mouseX, mouseY).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MouseGridInput, PacketMetadata.Important,NextIdFor(PacketType.MouseGridInput), NetworkService.MyClientId, payload);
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
			return _packetPool.Get<NetworkPacket>(PacketType.SpawnApproval, PacketMetadata.Critical,
				NextIdFor(PacketType.SpawnApproval), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildCommandRequest(int senderId, int commandId, byte[] args, PacketMetadata metadata)
		{
			byte[] payload = new NetCommandRequest(commandId, args).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.CommandRequest, metadata,
				NextIdFor(PacketType.CommandRequest), senderId, payload);
		}

		public NetworkPacket BuildCommandRejected(int commandId, string reason, int clientId)
		{
			byte[] payload = new NetCommandRejected(commandId, reason).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.CommandRejected, PacketMetadata.Important,
				NextIdFor(PacketType.CommandRejected), clientId, payload);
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

		public NetworkPacket BuildDisconnectTimeout(int disconnectedClientId)
		{
			byte[] payload = new NetDisconnectTimeout(disconnectedClientId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.DisconnectTimeout, PacketMetadata.Critical,
				NextIdFor(PacketType.DisconnectTimeout), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildMatchWinner(int winnerClientId)
		{
			byte[] payload = new NetMatchWinner(winnerClientId).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.MatchWinner, PacketMetadata.Critical,
				NextIdFor(PacketType.MatchWinner), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildRPCInvoke(List<int> path, int rpcId, byte[] args, PacketMetadata metadata)
		{
			byte[] payload = new NetRPCInvoke(path, rpcId, args).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.RPCInvoke, metadata,
				NextIdFor(PacketType.RPCInvoke), NetworkService.MyClientId, payload);
		}

		public NetworkPacket BuildChat(int senderClientId, string senderName, string text, int packetClientId)
		{
			byte[] payload = new NetChat(senderClientId, senderName, text).Serialize();
			return _packetPool.Get<NetworkPacket>(PacketType.Chat, PacketMetadata.Important,
				NextIdFor(PacketType.Chat), packetClientId, payload);
		}

		public NetworkPacket BuildReplicate(List<int> path, object newValue, Type valueType, PacketMetadata metadata)
		{
			Type lookupType = valueType.IsEnum ? Enum.GetUnderlyingType(valueType) : valueType;
			object replicateValue = valueType.IsEnum ? Convert.ChangeType(newValue, lookupType) : newValue;

			_netReplicates.TryGetValue(lookupType, out NetReplicate replicate);

			replicate.SetReplicateData(path, replicateValue);

			byte[] payload = replicate.Serialize();
			return _packetPool.Get<NetworkPacket>(replicate.GetReplicationType(), metadata,
				NextIdFor(replicate.GetReplicationType()), NetworkService.MyClientId, payload);
        }
	}
}