using Game.Model;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ServerUnitModel : MonoBehaviour, IPlaceable
	{
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		
		[Net(10000)] public int x;
		[Net(10001)] public int y;

		[Net(10002)] public int ownerId;
		[Net(10003)] public int factionId;
		public void SetUpNetwork(ServerMapManager mapManager, int ownerId, int faction)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);

			this.ownerId = ownerId;
			
			if (faction == 0 || faction == 2)
				faction = 0;
			else
				faction = 1;
			
			this.factionId = faction;
			GetComponent<ServerUnitView>().SetUpNetworkView(mapManager, faction);
		}

		public void Move(Vector2Int coord)
		{
			x = coord.x;
			y = coord.y;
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