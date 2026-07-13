using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;
using Random = System.Random;

namespace Game.ServerAuth
{
	public class ServerUnitModel : MonoBehaviour, IPlaceable
	{
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();

		[Net(10000)] public int x;
		[Net(10001)] public int y;

		[Net(10002)] public int ownerId;
		[Net(10003)] public int factionId;
		[Net(10004)] public int hp = GameRules.UnitHp;

		private Random rGen;

		public bool IsAlive => hp > 0;

		public void SetUpNetwork(ServerMapManager mapManager, int ownerId, int faction)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);

			this.ownerId = ownerId;

			if (faction == 0 || faction == 2)
				faction = 0;
			else
				faction = 1;

			this.factionId = faction;

			rGen = new Random(Mathf.RoundToInt(NetworkService.RandSeed));

			GetComponent<ServerUnitView>().SetUpNetworkView(mapManager, faction);
		}

		private void Update()
		{
			if (hp <= 0)
				Destroy(gameObject);
		}

		public void Move(Vector2Int coord)
		{
			x = coord.x;
			y = coord.y;
		}

		public void Attack(ServerUnitModel target)
		{
			int damage = RollDamage();

			target.hp -= damage;

			Debug.LogError("Damage dealt to unit: " + damage);
		}

		public void Attack(ServerCastleModel target)
		{
			int damage = RollDamage();

			target.hp -= damage;

			Debug.LogError("Damage dealt to castle: " + damage);
		}

		private int RollDamage()
		{
			return Mathf.RoundToInt((hp * 0.4f) + 3 + rGen.Next(3, 10));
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
