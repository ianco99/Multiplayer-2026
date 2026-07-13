using Game.Model;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ServerUnitModel : MonoBehaviour, IPlaceable
	{
		[Net(10000)] public int x;
		[Net(10001)] public int y;

		private int ownerId;
		public void SetUpNetwork(int ownerId)
		{
			this.ownerId = ownerId;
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