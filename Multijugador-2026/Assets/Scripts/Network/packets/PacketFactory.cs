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

        public NetworkPacket GetCustomPacket(PacketType packetType,
            PacketMetadata packetMetadata, uint packetId, int clientId,
            /*float timeStamp,*/
            byte[] payload)
        {
            return _packetPool.Get<NetworkPacket>(packetType, packetMetadata, packetId, clientId,
                payload);
        }

        public NetworkPacket BuildHandshakeClient(string clientName)
        {
            
            byte[] nameData = Encoding.UTF8.GetBytes(clientName);

            return _packetPool.Get<NetworkPacket>(PacketType.HandshakeClient, PacketMetadata.CriticalEncrypted, default(uint),
                0, nameData);
        }

        public NetworkPacket BuildHandshakeServer(Dictionary<int, Client> clients, int acknowledgeId, long randSeed)
        {
            byte[] payload = NetHandshakeAcknowledge.Serialize(clients, acknowledgeId, randSeed);
            return _packetPool.Get<NetworkPacket>(PacketType.HandshakeServer, PacketMetadata.CriticalEncrypted, default(uint), 0,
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
            return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeImportantSortable, packetId, clientId,
                BitConverter.GetBytes((int)packetType));
        }

        public NetworkPacket BuildCriticalAcknowledge(PacketType packetType, uint packetId, int clientId)
        {
            return _packetPool.Get<NetworkPacket>(packetType, PacketMetadata.AcknowledgeCritical, packetId, clientId, BitConverter.GetBytes((int)packetType));
        }
    }
}