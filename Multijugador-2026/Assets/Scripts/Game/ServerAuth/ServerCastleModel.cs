using Game.Model;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ServerCastleModel : MonoBehaviour, IPlaceable
	{
		[Net(10000)] public int x;
		[Net(10001)] public int y;

		private int ownerId;

		public void SetUpNetwork(int ownerId, int faction)
		{
			this.ownerId = ownerId;

			if (faction == 0 || faction == 2)
				faction = 0;
			else
				faction = 1;
			
			GetComponent<ServerCastleView>().SetUpNetworkView(faction);
		}

		public int GetX()
		{
			return x;
		}

		public int GetY()
		{
			return y;
		}

		public void SetX(int x)
		{
			this.x = x;
		}

		public void SetY(int y)
		{
			this.y = y;
		}
	}
}