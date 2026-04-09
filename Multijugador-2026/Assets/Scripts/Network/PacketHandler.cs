using System;
using System.Collections.Generic;
using System.Net;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.Messages;
using Network.Packets;

namespace Network
{
    public static class PacketHandler
    {
        private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();


        private static readonly Dictionary<PacketType, Func<IMessage>> _handlers = new()
        {
            { PacketType.HandshakeClient, () => new NetHandShake() },
            { PacketType.HandshakeServer, () => new NetHandshakeServer() },
            { PacketType.AddClient, () => new NetAddClient() },
            { PacketType.Ping, () => new NetPing() },
            { PacketType.Pong, () => new NetPong() },
            { PacketType.DisconnectNotify, () => new NetDisconnectNotify() }
        };

        public static void HandlePacket(byte[] packet)
        {
            bool isPacketEncrypted = BitConverter.ToBoolean(packet, 0);

            if (isPacketEncrypted)
                packet = DecryptPacket(packet);

            NetworkPacket netPacket = NetworkPacket.DeserializePacket(packet);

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
                else if(netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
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

        public static void HandleFirstPacket(byte[] packet, IPEndPoint ipEndPoint)
        {
            bool isPacketEncrypted = BitConverter.ToBoolean(packet, 0);

            if (isPacketEncrypted)
            {
                packet = DecryptPacket(packet);
                NetworkPacket netPacket = NetworkPacket.DeserializePacket(packet);

                if (netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
                {
                    EventBus.Raise<ReceivedFirstCriticalPacketEvent>(netPacket, ipEndPoint);
                }
            }
        }


        //TODO: Implementation
        private static byte[] DecryptPacket(byte[] package)
        {
            return package;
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
                EventBus.Raise<SentImportantPacketEvent>(netPacket);
            }
            else if(netPacket.packetMetadata.HasFlag(PacketMetadata.ImportantSortable))
            {
                EventBus.Raise<SentImportantSortablePacketEvent>(netPacket);
            }
            else if(netPacket.packetMetadata.HasFlag(PacketMetadata.Important))
            {
                EventBus.Raise<SentImportantPacketEvent>(netPacket);
            }
        }
    }
}