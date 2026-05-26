using System;
using System.Net;

namespace NetBanana
{
	public class Client
	{
		public float timeStamp;
		public int id;
		public string name;
		public IPEndPoint ipEndPoint;
		public DateTime lastPing;
		public float lastPingElapsed;
		public float lastActivityElapsed;

		//Server constructor
		public Client(IPEndPoint ipEndPoint, int id, float timeStamp, string name)
		{
			this.timeStamp = timeStamp;
			this.id = id;
			this.ipEndPoint = ipEndPoint;
			this.name = name;
			lastPing = DateTime.UtcNow;
			lastPingElapsed = 0;
		}

		//Client constructor
		public Client(int id, string name)
		{
			this.id = id;
			this.name = name;
			timeStamp = 0;
			ipEndPoint = null;
			lastPing = DateTime.UtcNow;
			lastPingElapsed = 0;
		}

		public void UpdatePing(DateTime lastPing)
		{
			this.lastPing = lastPing;
		}

		public void UpdatePingElapsed(float count)
		{
			lastPingElapsed += count;
		}
	}
}