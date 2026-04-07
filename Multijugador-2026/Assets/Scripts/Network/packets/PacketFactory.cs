using System;
using System.Collections.Generic;
using System.Text;
using ianco99.ToolBox.Pool;
using ianco99.ToolBox.Services;
using Network.Packets;

namespace Network.packets
{
	internal sealed class PacketFactory : IService
	{
		public bool IsPersistance { get; }
		private ConcurrentPool _packetPool;
		

		public NetworkPacket GetPacket(params object[] args)
		{
			return _packetPool.Get<NetworkPacket>(args);
		}

		public NetworkPacket GetCustomPacket(bool isPacketEncrypted, PacketType packetType,
			PacketMetadata packetMetadata, uint packetId, int clientId,
			float timeStamp,
			byte[] payload, int checksum1, int checksum2)
		{
			
			return _packetPool.Get<NetworkPacket>(isPacketEncrypted, packetType, packetId, clientId, /*timeStamp,*/ payload,
				checksum1, checksum2);
		}

		public NetworkPacket BuildHandshakeClient(int clientId, string clientName)
		{
			byte[] nameData = Encoding.UTF8.GetBytes(clientName);
			
			return _packetPool.Get<NetworkPacket>(true, PacketType.HandshakeClient, 0, clientId, nameData);
		}

		public NetworkPacket BuildHandshakeServer()
		{
		}

		public NetworkPacket BuildPingClient()
		{
		}

		public NetworkPacket BuildPongServer()
		{
		}
	}
}