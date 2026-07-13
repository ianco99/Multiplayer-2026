using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.interfaces;
using NetBanana.Logs;
using NetBanana.Messages;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Messages.FundamentalTypes;
using NetBanana.Packets;
using NetBanana.Security;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;

namespace NetBanana
{
    internal static class PacketHandler
    {
        private static EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

        private static NetworkRandomRegistry NetworkRandomRegistry =>
            ServiceProvider.Instance.GetService<NetworkRandomRegistry>();

        private static Aes decryptAES;

        private static int randomSeed;
        private static int seed;

        private static Dictionary<int, IMessage> _messageHandlers;
        private static Dictionary<PacketMetadata, MetadataHandler> _metadataHandlers;

        public static void Init()
        {
            Teardown();

            _messageHandlers = new Dictionary<int, IMessage>()
            {
                { PacketType.HandshakeClient.Value, new NetHandShake() },
                { PacketType.HandshakeServer.Value, new NetHandshakeAcknowledge() },
                { PacketType.AddClient.Value, new NetAddClient() },
                { PacketType.Ping.Value, new NetPing() },
                { PacketType.Pong.Value, new NetPong() },
                { PacketType.MatchRequest.Value, new NetMatchRequest() },
                { PacketType.MatchFound.Value, new NetMatchFound() },
                { PacketType.MatchRequestRejected.Value, new NetMatchRequestRejected() },
                { PacketType.ServerRedirect.Value, new NetServerRedirect() },
                { PacketType.GameplayTest.Value, new NetGameplayTest() },
                { PacketType.DisconnectNotify.Value, new NetDisconnectNotify() },
                { PacketType.DisconnectTimeout.Value, new NetDisconnectTimeout() },
                { PacketType.MatchWinner.Value, new NetMatchWinner() },
                { PacketType.GameStart.Value, new NetGameStart() },
                { PacketType.SpawnRequest.Value, new NetSpawnRequest() },
                { PacketType.SpawnApproval.Value, new NetSpawnApproval() },
                { PacketType.DespawnRequest.Value, new NetDespawnRequest() },
                { PacketType.Despawn.Value, new NetDespawn() },
                { PacketType.CommandRequest.Value, new NetCommandRequest() },
                { PacketType.CommandRejected.Value, new NetCommandRejected() },

                { PacketType.MouseGridInput.Value, new NetMouseGridInput() },

                { PacketType.ReplicateField.Value, new NetReplicate() },
                { PacketType.ReplicateSByte.Value, new NetReplicateSByte() },
                { PacketType.ReplicateByte.Value, new NetReplicateByte() },
                { PacketType.ReplicateShort.Value, new NetReplicateShort() },
                { PacketType.ReplicateUShort.Value, new NetReplicateUShort() },
                { PacketType.ReplicateInt.Value, new NetReplicateInt() },
                { PacketType.ReplicateUInt.Value, new NetReplicateUInt() },
                { PacketType.ReplicateLong.Value, new NetReplicateLong() },
                { PacketType.ReplicateULong.Value, new NetReplicateULong() },
                { PacketType.ReplicateFloat.Value, new NetReplicateFloat() },
                { PacketType.ReplicateDouble.Value, new NetReplicateDouble() },
                { PacketType.ReplicateDecimal.Value, new NetReplicateDecimal() },
                { PacketType.ReplicateBool.Value, new NetReplicateBool() },
                { PacketType.ReplicateChar.Value, new NetReplicateChar() },
                { PacketType.ReplicateString.Value, new NetReplicateString() },

                { PacketType.RPCInvoke.Value, new NetRPCInvoke() },

                { PacketType.Chat.Value, new NetChat() },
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

        public static void Teardown()
        {
            if (_metadataHandlers != null)
            {
                foreach (MetadataHandler handler in _metadataHandlers.Values)
                {
                    handler.Teardown();
                }

                _metadataHandlers = null;
            }
        }

        public static void RegisterMessage(PacketType packetType, IMessage prototype)
        {
            if (_messageHandlers == null)
            {
                _messageHandlers = new Dictionary<int, IMessage>();
            }

            _messageHandlers.Add(packetType.Value, prototype);
        }

        public static void UnregisterMessage(PacketType packetType)
        {
            if (_messageHandlers != null)
            {
                _messageHandlers.Remove(packetType.Value);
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
            if (!netPacket.packetMetadata.HasFlag(PacketMetadata.Critical))
                return;

            if (netPacket.packetMetadata.HasFlag(PacketMetadata.Acknowledge))
            {
                EventBus.Raise<ReceivedAcknowledgeCriticalPacketEvent>(netPacket.packetType, netPacket.packetId, netPacket.clientId);
                return;
            }

            EventBus.Raise<ReceivedFirstCriticalPacketEvent>(netPacket, ipEndPoint.Address.GetAddressBytes(), ipEndPoint.Port);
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
            NetBananaConsole.Log($"Replicate: Finding message for: {packetType}");
            IMessage message;

            message = _messageHandlers[packetType.Value];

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