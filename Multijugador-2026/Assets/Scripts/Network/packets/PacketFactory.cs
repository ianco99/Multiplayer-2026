using System;
using System.Collections.Generic;
using System.Text;
using ianco99.ToolBox.Pool;
using ianco99.ToolBox.Services;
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

        public NetworkPacket GetCustomPacket(bool isPacketEncrypted, PacketType packetType,
            PacketMetadata packetMetadata, uint packetId, int clientId,
            /*float timeStamp,*/
            byte[] payload, int checksum1, int checksum2)
        {
            return _packetPool.Get<NetworkPacket>(isPacketEncrypted, packetType, packetMetadata, packetId, clientId, /*timeStamp,*/
                payload);
        }

        public NetworkPacket BuildHandshakeClient(int clientId, string clientName)
        {
            byte[] nameData = Encoding.UTF8.GetBytes(clientName);

            return _packetPool.Get<NetworkPacket>(true, PacketType.HandshakeClient, PacketMetadata.Critical, default(uint),
                clientId, nameData);
        }

        public NetworkPacket BuildHandshakeServer(Dictionary<int, Client> clients, int acknowledgeId)
        {
            byte[] payload = NetHandshakeServer.Serialize(clients, acknowledgeId);
            return _packetPool.Get<NetworkPacket>(true, PacketType.HandshakeServer, PacketMetadata.Critical, default(uint), 0,
                payload);
        }

        public NetworkPacket BuildPingClient()
        {
            return _packetPool.Get<NetworkPacket>(false, PacketType.Ping, PacketMetadata.Important, 0, 0,
                Array.Empty<byte>());
        }

        public NetworkPacket BuildImportantAcknowledge(PacketType packetType, uint packetId, int clientId)
        {
            return _packetPool.Get<NetworkPacket>(false, packetType, PacketMetadata.AcknowledgeImportant, packetId, clientId,
                BitConverter.GetBytes((int)packetType));
        }

        public NetworkPacket BuildImportantSortableAcknowledge(PacketType packetType, uint packetId, int clientId)
        {
            return _packetPool.Get<NetworkPacket>(false, packetType, PacketMetadata.AcknowledgeImportantSortable, packetId, clientId,
                BitConverter.GetBytes((int)packetType));
        }

        public NetworkPacket BuildCriticalAcknowledge(PacketType packetType, uint packetId, int clientId)
        {
            return _packetPool.Get<NetworkPacket>(false, packetType, PacketMetadata.AcknowledgeCritical, packetId, clientId, BitConverter.GetBytes((int)packetType));
        }
    }
}