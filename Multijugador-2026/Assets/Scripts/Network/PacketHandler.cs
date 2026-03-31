using System;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using Network.Events;
using Network.Messages;
using Network.Packets;

namespace Network
{
    public class PacketHandler
    {
        private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();


        private static readonly Dictionary<PacketType, Func<IMessage>> _handlers = new()
        {
            { PacketType.HandshakeClient, () => new NetHandShake() },
            { PacketType.HandshakeAcknowledge, () => new NetHandshakeAcknowledge() },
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


            if (netPacket.PacketType.HasFlag(PacketMetaData.None))
            {
                EventBus.Raise<ReceivedSimplePacketEvent>(packet);
            }
            else
            {
                if (netPacket.PacketType.HasFlag(PacketMetaData.Critical))
                {
                    EventBus.Raise<ReceivedCriticalPacketEvent>(packet);
                }
                else
                {
                    if (netPacket.PacketType.HasFlag(PacketMetaData.Sortable) &&
                        netPacket.PacketType.HasFlag(PacketMetaData.Important))
                    {
                        EventBus.Raise<ReceivedImportantSortablePacketEvent>(packet);
                    }
                    else if (netPacket.PacketType.HasFlag(PacketMetaData.Important))
                    {
                        EventBus.Raise<ReceivedImportantPacketEvent>(packet);
                    }
                    else if (netPacket.PacketType.HasFlag(PacketMetaData.Sortable))
                    {
                        EventBus.Raise<ReceivedSortablePacketEvent>(packet);
                    }
                }
            }
        }

        //TODO: Implementation
        private static byte[] DecryptPacket(byte[] package)
        {
            return package;
        }

        public static IMessage ParsePackage(byte[] package)
        {
            int messageType = BitConverter.ToInt32(package, 0);

            IMessage message = _handlers[(PacketType)messageType].Invoke();

            message.LoadData(package);

            return message;
        }

        public static IMessage GetMessage(PacketType packetType, byte[] payload)
        {
            IMessage message = _handlers[packetType].Invoke();

            message.LoadData(payload);

            return message;
        }
    }
}