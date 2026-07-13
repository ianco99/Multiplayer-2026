using Game.Model;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ServerCastleModel : MonoBehaviour, IPlaceable
	{
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		[Net(10000)] public int x;
		[Net(10001)] public int y;

		[Net(10002)] private int ownerId;
		[Net(10003)] private int factionid;

		public void SetUpNetwork(int ownerId, int faction)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);

			this.ownerId = ownerId;
			this.factionid = faction;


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