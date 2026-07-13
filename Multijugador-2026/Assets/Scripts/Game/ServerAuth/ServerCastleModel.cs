using Game.Model;
using Game.Simulation;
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
		[Net(10003)] public int factionId;
		[Net(10004)] public int hp = GameRules.CastleHp;

		private bool destroyed = false;

		public bool IsDestroyed => hp <= 0;

		public void SetUpNetwork(int ownerId, int faction)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);

			this.ownerId = ownerId;
			this.factionId = faction;

			if (faction == 0 || faction == 2)
				faction = 0;
			else
				faction = 1;

			GetComponent<ServerCastleView>().SetUpNetworkView(faction);
		}

		private void Update()
		{
			if (hp > 0 || destroyed)
				return;

			destroyed = true;

			Debug.LogError("Castle of faction " + factionId + " destroyed");

			EventBus.Raise<CastleDestroyedEvent>(factionId);

			Destroy(gameObject);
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
