using System;
using System.Collections;
using System.Collections.Generic;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.Model
{
	public sealed class UnitModel : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		[Net(1001)] public int hp;
		[Net(1002)] public int x;
		[Net(1003)] public int y;
		[Net(1004)] private int targetX;
		[Net(1005)] private int targetY;

		public int ownerId = -1;

		private MapManager mapManager;

		private void Awake()
		{
			hp = 8;
			mapManager = FindFirstObjectByType<MapManager>();
		}

		public bool IsAlive => hp > 0;

		public void SetUpNetwork(int ownerId)
		{
			Debug.LogError("SETUP: " + ownerId);
			this.ownerId = ownerId;

			EventBus.Raise<StartRootEvent>(GetType(), this, ownerId);
		}

		public List<Vector2Int> GetAvailableMoves()
		{
			return mapManager.GetAvailableMoves(this);
		}

		public void Attack(UnitModel target)
		{
			targetX = target.x;
			targetY = target.y;
			StartCoroutine(WaitForData());
		}

		private IEnumerator WaitForData()
		{
			yield return new WaitForSeconds(0.5f);
			TargetAttack();
		}


		[RPC(10001)]
		private void TargetAttack()
		{
			UnitModel occupant = mapManager.GetOccupant(new Vector2Int(targetX, targetY));
			if (occupant == null)
				return;

			occupant.hp -= 8;
			Destroy(occupant.gameObject);
		}
	}
}