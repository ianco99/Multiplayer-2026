using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.Messages;
using Network.Packets;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;

namespace Network
{
	public static class PacketHandler
	{
		private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		private static Aes encryptAES;
		private static Aes decryptAES;

		private static int randomSeed;
		private static int seed;


		private static readonly Dictionary<PacketType, Func<IMessage>> _handlers = new()
		{
			{ PacketType.HandshakeClient, () => new NetHandShake() },
			{ PacketType.HandshakeServer, () => new NetHandshakeAcknowledge() },
			{ PacketType.AddClient, () => new NetAddClient() },
			{ PacketType.Ping, () => new NetPing() },
			{ PacketType.Pong, () => new NetPong() },
			{ PacketType.DisconnectNotify, () => new NetDisconnectNotify() }
		};

		public static void HandlePacket(NetworkPacket netPacket)
		{
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
				netPacket.payload = DecryptPayload(netPacket.payload);
			}

			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Simple))
			{
				EventBus.Raise<ReceivedSimplePacketEvent>(netPacket);
			}
			else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
			{
				if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important)
				    && netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable))
				{
					EventBus.Raise<ReceivedImportantSortableAcknowledgePacketEvent>(netPacket);
				}
				else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
				{
					EventBus.Raise<ReceivedImportantAcknowledgePacketEvent>(netPacket);
				}
			}
			else
			{
				if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
				{
					EventBus.Raise<ReceivedCriticalPacketEvent>(netPacket);
				}
				else
				{
					if (netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable) &&
					    netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
					{
						EventBus.Raise<ReceivedImportantSortablePacketEvent>(netPacket);
					}
					else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
					{
						EventBus.Raise<ReceivedImportantPacketEvent>(netPacket);
					}
					else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Sortable))
					{
						EventBus.Raise<ReceivedSortablePacketEvent>(netPacket);
					}
				}
			}
		}

		public static void HandleFirstPacket(NetworkPacket netPacket, IPEndPoint ipEndPoint)
		{
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
				netPacket.payload = DecryptPayload(netPacket.payload);

				if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
				{
					EventBus.Raise<ReceivedFirstCriticalPacketEvent>(netPacket, ipEndPoint);
				}
			}
		}


		private static byte[] DecryptPayload(byte[] payload)
		{
			//return NetworkPacket.DecryptBytes(payload);
			return payload;
		}

		
        public static IMessage GetMessage(PacketType packetType, byte[] payload)
		{
			IMessage message = _handlers[packetType].Invoke();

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