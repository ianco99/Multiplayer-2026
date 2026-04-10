using System.Net;
using ianco99.ToolBox.Events;
using Network.Packets;

namespace Network.Events
{
	public struct AcknowledgeFirstCriticalPacketEvent : IEvent
	{
		public NetworkPacket netPacket;
		public IPEndPoint ipEndPoint;
		public void Assign(params object[] parameters)
		{
			netPacket = (NetworkPacket)parameters[0];
			ipEndPoint = (IPEndPoint)parameters[1];
		}

		public void Reset()
		{
			netPacket = default(NetworkPacket);
			ipEndPoint = null;
		}
	}
}