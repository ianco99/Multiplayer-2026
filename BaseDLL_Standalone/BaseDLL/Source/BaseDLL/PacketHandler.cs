using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Logs;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Packets;

namespace Network
{
	internal static class PacketHandler
	{
		private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		private static NetworkRandomRegistry NetworkRandomRegistry =>
			ServiceProvider.Instance.GetService<NetworkRandomRegistry>();

		private static Aes decryptAES;

		private static int randomSeed;
		private static int seed;

		private static Dictionary<PacketType, IMessage> _messageHandlers;
		private static Dictionary<PacketMetadata, MetadataHandler> _metadataHandlers;

		public static void Init()
		{
			_messageHandlers = new Dictionary<PacketType, IMessage>()
			{
				{ PacketType.HandshakeClient, new NetHandShake() },
				{ PacketType.HandshakeServer, new NetHandshakeAcknowledge() },
				{ PacketType.AddClient, new NetAddClient() },
				{ PacketType.Ping, new NetPing() },
				{ PacketType.Pong, new NetPong() },
				{ PacketType.MatchRequest, new NetMatchRequest() },
				{ PacketType.MatchFound, new NetMatchFound() },
				{ PacketType.MatchRequestRejected, new NetMatchRequestRejected() },
				{ PacketType.ServerRedirect, new NetServerRedirect() },
				{ PacketType.GameplayTest, new NetGameplayTest() },
				{ PacketType.DisconnectNotify, new NetDisconnectNotify() },
				{ PacketType.SpawnRequest, new NetSpawnRequest() },
				{ PacketType.SpawnApproval, new NetSpawnApproval() },
				{ PacketType.DespawnRequest, new NetDespawnRequest() },
				{ PacketType.Despawn, new NetDespawn() }
			};

			_metadataHandlers = new Dictionary<PacketMetadata, MetadataHandler>()
			{
				{ PacketMetadata.Simple, new SimplePacketHandler()},
				{ PacketMetadata.Sortable, new SortablePacketHandler()},
				{ PacketMetadata.Important, new ImportantPacketHandler()},
				{ PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler()},
				{ PacketMetadata.Critical, new CriticalPacketHandler()},
			};
		}

		public static void RegisterMessage(PacketType packetType, IMessage prototype)
		{
			if (_messageHandlers == null)
			{
				_messageHandlers = new Dictionary<PacketType, IMessage>();
			}
			_messageHandlers[packetType] = prototype;
		}

		public static void UnregisterMessage(PacketType packetType)
		{
			if (_messageHandlers != null)
			{
				_messageHandlers.Remove(packetType);
			}
		}

		public static void HandlePacket(NetworkPacket netPacket, IPEndPoint ipEndPoint)
		{
			
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
				netPacket.payload = DecryptPayload(netPacket);
			}

			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Simple))
			{
				EventBus.Raise<ReceivedSimplePacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
			}
			else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
			{
				if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important)
				    && netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable))
				{
					EventBus.Raise<ReceivedImportantSortableAcknowledgePacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
				}
				else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
				{
					EventBus.Raise<ReceivedImportantAcknowledgePacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
				}
				else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
				{
					EventBus.Raise<ReceivedAcknowledgeCriticalPacketEvent>(netPacket.packetType, netPacket.packetId, netPacket.clientId);
				}
			}
			else
			{
				if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
				{
					EventBus.Raise<ReceivedCriticalPacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
				}
				else
				{
					if (netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable) &&
					    netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
					{
						EventBus.Raise<ReceivedImportantSortablePacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
					}
					else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
					{
						EventBus.Raise<ReceivedImportantPacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
					}
					else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable))
					{
						EventBus.Raise<ReceivedSortablePacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
					}
				}
			}
		}

		public static void HandleFirstPacket(NetworkPacket netPacket, IPEndPoint ipEndPoint)
		{
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
			{
				EventBus.Raise<ReceivedFirstCriticalPacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
			}
		}


		private static byte[] DecryptPayload(NetworkPacket netPacket)
		{
			NetBananaConsole.Error("Encrypted length: " + netPacket.payload.Length);

			for (int i = 0; i < netPacket.payload.Length; i++)
			{
                NetBananaConsole.Error("ENCRYPTED: " + netPacket.payload[i]);
			}

			byte[] soso = NetworkRandomRegistry.DecryptPayload(netPacket);

            NetBananaConsole.Error("Decrypted length: " + soso.Length);
			for (int i = 0; i < soso.Length; i++)
			{
				NetBananaConsole.Error("DECRYPTED: " + soso[i]);
			}

			return soso;
		}


		public static IMessage GetMessage(PacketType packetType, byte[] payload)
		{
			IMessage message = _messageHandlers[packetType];

			message.LoadData(payload);

			return message;
		}

		public static void RegisterPacketToSend(NetworkPacket netPacket)
		{
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
			{
				EventBus.Raise<SentCriticalPacketEvent>(netPacket);
			}
			else if (netPacket.packetMetadata.HasFlag(PacketMetadata.ImportantSortable))
			{
				EventBus.Raise<SentImportantSortablePacketEvent>(netPacket);
			}
			else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
			{
				EventBus.Raise<SentImportantPacketEvent>(netPacket);
			}
		}
	}
}