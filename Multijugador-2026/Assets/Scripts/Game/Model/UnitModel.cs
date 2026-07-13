using System.Collections;
using System.Collections.Generic;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Reflection;
using TMPro;
using UnityEngine;
using Random = System.Random;

namespace Game.Model
{
	public sealed class UnitModel : MonoBehaviour, IPlaceable
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		[Net(1001)] public int hp;
		[Net(1002)] public int x;
		[Net(1003)] public int y;
		[Net(1004)] private int targetX;
		[Net(1005)] private int targetY;
		[Net(1006)] private int targetMovementX;
		[Net(1007)] private int targetMovementY;

		[SerializeField] private TMPro.TextMeshProUGUI healthText;

		public int ownerId = -1;

		private MapManager mapManager;

		private Random rGen;

		private void Awake()
		{
			hp = 8;
			mapManager = FindFirstObjectByType<MapManager>();
		}

		private void Update()
		{
			healthText.text = hp.ToString();
			
			if(hp <= 0)
				Destroy(gameObject);
		}

		public bool IsAlive => hp > 0;

		public void SetUpNetwork(int ownerId)
		{
			this.ownerId = ownerId;

			EventBus.Raise<StartRootEvent>(GetType(), this, ownerId);

			rGen = new Random(Mathf.RoundToInt(NetworkService.RandSeed));
		}

		public List<Vector2Int> GetAvailableMoves()
		{
			return mapManager.GetAvailableMoves(this);
		}

		public void Move(Vector2Int coord)
		{
			targetMovementX = coord.x;
			targetMovementY = coord.y;
			StartCoroutine(WaitForMovementData());
		}

		private IEnumerator WaitForMovementData()
		{
			yield return new WaitForSeconds(0.5f);
			TargetMove();
		}

		[RPC(10003)]
		private void TargetMove()
		{
			Vector2Int target = new Vector2Int(targetMovementX, targetMovementY);

			if (!mapManager.MoveOccupant(this, target))
				return;

			Vector3 world = mapManager.GridToWorld(target);
			transform.position = new Vector3(world.x, transform.position.y, world.z);
		}

		public void Attack(UnitModel target)
		{
			targetX = target.x;
			targetY = target.y;
			StartCoroutine(WaitForData());
		}

		public void Attack(CastleModel castleTarget)
		{
			targetX = castleTarget.x;
			targetY = castleTarget.y;
			StartCoroutine(WaitForAttackCastle());
		}

		private IEnumerator WaitForAttackCastle()
		{
			yield return new WaitForSeconds(0.5f);
			TargetCastleAttack();
		}

		private IEnumerator WaitForData()
		{
			yield return new WaitForSeconds(0.5f);
			TargetAttack();
		}


		[RPC(10001)]
		private void TargetAttack()
		{
			UnitModel occupant = (UnitModel)mapManager.GetOccupant(new Vector2Int(targetX, targetY));
			if (occupant == null)
				return;


			int damage = Mathf.RoundToInt((hp * 0.4f) + 3 + rGen.Next(3, 10));

			occupant.hp -= damage;

			Debug.LogError("Damage dealt: " + damage);

			if (occupant.hp <= 0)
			{
				mapManager.RemoveOccupant(new Vector2Int(targetX, targetY));
				Destroy(occupant.gameObject);
			}
		}

		[RPC(10002)]
		private void TargetCastleAttack()
		{
			CastleModel occupant = (CastleModel)mapManager.GetOccupant(new Vector2Int(targetX, targetY));

			if (occupant == null)
				return;

			int damage = Mathf.RoundToInt((hp * 0.4f) + 3 + rGen.Next(3, 10));

			occupant.hp -= damage;

			Debug.LogError("Damage dealt: " + damage);

			if (occupant.hp <= 0)
			{
				mapManager.RemoveOccupant(new Vector2Int(targetX, targetY));
				EventBus.Raise<CastleDestroyedEvent>(occupant.ownerId);
				Destroy(occupant.gameObject);
			}
		}

		public void ServerAttack(UnitModel target)
		{
			targetX = target.x;
			targetY = target.y;
		}

		public void ServerAttack(CastleModel castleTarget)
		{
			targetX = castleTarget.x;
			targetY = castleTarget.y;
			
		}

		private IEnumerator WaitForServerData(bool unit)
		{
			yield return new WaitForSeconds(0.5f);
			if(unit) ServerUnitAttack();
			else ServerCastleAttack();
		}

		private void ServerCastleAttack()
		{
			UnitModel occupant = (UnitModel)mapManager.GetOccupant(new Vector2Int(targetX, targetY));
			if (occupant == null)
				return;


			int damage = Mathf.RoundToInt((hp * 0.4f) + 3 + rGen.Next(3, 10));

			occupant.hp -= damage;

			Debug.LogError("Damage dealt: " + damage);

			if (occupant.hp <= 0)
			{
				mapManager.RemoveOccupant(new Vector2Int(targetX, targetY));
			}
		}

		private void ServerUnitAttack()
		{
			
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