using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.interfaces;
using Network.Messages;
using Network.Packets;
using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using UnityEngine;

namespace Network
{
	public static class PacketHandler
	{
		private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		private static NetworkRandomRegistry NetworkRandomRegistry =>
			ServiceProvider.Instance.GetService<NetworkRandomRegistry>();

		private static Aes decryptAES;

		private static int randomSeed;
		private static int seed;


		private static Dictionary<PacketType, IMessage> _handlers;

		private static readonly Dictionary<PacketMetadata, MetadataHandler> _metadataHandlers = new()
		{
			{ PacketMetadata.Critical, new CriticalPacketHandler() },
			{ PacketMetadata.Important, new ImportantPacketHandler() },
			{ PacketMetadata.Sortable, new SortablePacketHandler() },
			{ PacketMetadata.Simple, new SimplePacketHandler() },
			{ PacketMetadata.ImportantSortable, new ImportantSortablePacketHandler() },
		};

		public static void Init()
		{
			_handlers = new()
			{
				{ PacketType.HandshakeClient, new NetHandShake() },
				{ PacketType.HandshakeServer, new NetHandshakeAcknowledge() },
				{ PacketType.AddClient, new NetAddClient() },
				{ PacketType.Ping, new NetPing() },
				{ PacketType.Pong, new NetPong() },
				{ PacketType.DisconnectNotify, new NetDisconnectNotify() }
			};
		}

		public static void HandlePacket(NetworkPacket netPacket)
		{
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Encrypted))
			{
				netPacket.payload = DecryptPayload(netPacket);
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
				else if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
				{
					EventBus.Raise<ReceivedAcknowledgeCriticalPacketEvent>(netPacket);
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
			if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
			{
				EventBus.Raise<ReceivedFirstCriticalPacketEvent>(netPacket, ipEndPoint);
			}
		}


		private static byte[] DecryptPayload(NetworkPacket netPacket)
		{
			// if (packetMetadata.HasFlag(PacketMetadata.Critical))
			// {
			// }
			// else if (packetMetadata.HasFlag(PacketMetadata.Important) &&
			//          packetMetadata.HasFlag(PacketMetadata.Sortable))
			// {
			// }
			// else if (packetMetadata.HasFlag(PacketMetadata.Important))
			// {
			// }
			// else if (packetMetadata.HasFlag(PacketMetadata.Sortable))
			// {
			// }
			// else if (packetMetadata.HasFlag(PacketMetadata.Simple))
			// {
			// }
			// else
			// {
			// 	throw new Exception($"Can't handle encryption for {packetMetadata} metadata");
			// }

			Debug.LogError("Encrypted length: " + netPacket.payload.Length);

			for (int i = 0; i < netPacket.payload.Length; i++)
			{
				Debug.LogError("ENCRYPTED: " + netPacket.payload[i]);
			}

			byte[] soso = NetworkRandomRegistry.DecryptPayload(netPacket);

			Debug.LogError("Decrypted length: " + soso.Length);
			for (int i = 0; i < soso.Length; i++)
			{
				Debug.LogError("DECRYPTED: " + soso[i]);
			}

			return soso;

			//return payload;
		}


		public static IMessage GetMessage(PacketType packetType, byte[] payload)
		{
			IMessage message = _handlers[packetType];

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