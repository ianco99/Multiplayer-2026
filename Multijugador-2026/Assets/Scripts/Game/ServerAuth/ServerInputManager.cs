using System;
using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
using Gameplay;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.Events;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Reflection;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ServerInputManager : MonoBehaviour
	{
		private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		[SerializeField] private ServerGameManager serverGameManager;
		[SerializeField] private ServerMapManager serverMapManager;

		[Net(10001)] public int selectedCoordX;
		[Net(10002)] public int selectedCoordY;
		[Net(10003)] public int selectedMode = -1;

		private void Awake()
		{
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(OnGameStart);
		}

		private void OnGameStart(in ProcessPacketEvent<NetGameStart> callback)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);

			if (GameSession.bootstrappedSession)
				EventBus.Subscribe<ProcessPacketEvent<NetMouseGridInput>>(HandleClientInteraction);
		}

		private void HandleClientInteraction(in ProcessPacketEvent<NetMouseGridInput> callback)
		{
			Debug.LogError("Handling packet id=" + callback.packet.packetId + " from client: " + callback.packet.clientId);
			if (callback.packet.clientId != serverGameManager.currentTurn)
				return;

			Debug.LogError("Received ClientInteraction");


			OnMouseInputHandle(callback);
		}


		private void OnMouseInputHandle(in ProcessPacketEvent<NetMouseGridInput> callback)
		{
			InteractionMode interactionMode = (InteractionMode)callback.message.mouseClick;

			switch (interactionMode)
			{
				case InteractionMode.Move:
					if (!CanAfford(1))
						return;


					break;
				case InteractionMode.Create:
					if (!CanAfford(2))
						return;


					break;
				case InteractionMode.Attack:
					if (!CanAfford(2))
						return;

					break;
				default:
					throw new ArgumentOutOfRangeException();
			}

			Debug.LogError($"Could afford {interactionMode}");
			if (new Vector2Int(selectedCoordX, selectedCoordY) == Vector2Int.zero)
			{
				Debug.LogError("No selection");
				IPlaceable occupant = serverMapManager.GetOccupant(new Vector2Int(callback.message.mouseWorldPosX,
					callback.message.mouseWorldPosY));

				Debug.LogError("Gotten occupant in " + occupant.GetX() + ", " + occupant.GetY());
				if (occupant is ServerUnitModel unit)
				{
					Debug.LogError("Occupant is unit: " + unit.factionId);
					if (unit.factionId == callback.packet.clientId)
					{
						Debug.LogError("Occupant is mine");
						selectedCoordX = callback.message.mouseWorldPosX;
						selectedCoordY = callback.message.mouseWorldPosY;
						selectedMode = callback.message.mouseClick;
					}
				}
			}
			else
			{
				Vector2Int target =
					new Vector2Int(callback.message.mouseWorldPosX, callback.message.mouseWorldPosY);

				ServerUnitModel actingUnit =
					serverMapManager.GetOccupant(new Vector2Int(selectedCoordX, selectedCoordY)) as ServerUnitModel;

				Debug.LogError("trying execution");
				if (actingUnit == null || actingUnit.factionId != callback.packet.clientId)
					return;

				Debug.LogError("Acting unit is sucessful");
				//if (!IsLegalTarget(actingUnit, interactionMode, target))
				//	return;

				Debug.LogError("Executing action");
				Execute(actingUnit, interactionMode, target);
			}
		}

		private void Execute(ServerUnitModel unit, InteractionMode mode, Vector2Int coord)
		{
			if (serverMapManager.IsOccupied(coord)) return;

			Debug.LogError("Executing not occupied action");
			unit.Move(coord);

			Spend(GameRules.MoveCost);
		}

		private bool IsLegalTarget(ServerUnitModel unit, InteractionMode mode, Vector2Int target)
		{
			if (mode == InteractionMode.Attack)
			{
				List<Vector2Int> enemies = GetAttackableEnemies(unit);

				for (int i = 0; i < enemies.Count; i++)
				{
					if (enemies[i] == target)
						return true;
				}

				return false;
			}

			List<Vector2Int> moves = serverMapManager.GetAvailableMoves(unit);

			for (int i = 0; i < moves.Count; i++)
			{
				if (moves[i] == target)
					return true;
			}

			return false;
		}

		public List<Vector2Int> GetAttackableEnemies(ServerUnitModel unit)
		{
			List<Vector2Int> enemies = new List<Vector2Int>();

			for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0) continue;

				Vector2Int coord = new Vector2Int(unit.x + dx, unit.y + dy);
				if (!serverMapManager.InBounds(coord) || !serverMapManager.IsOccupied(coord)) continue;

				IPlaceable placeable = serverMapManager.GetOccupant(coord);

				if (placeable is UnitModel occupant)
				{
					if (occupant.ownerId != unit.ownerId)
					{
						enemies.Add(coord);
					}
				}
				else if (placeable is CastleModel castle)
				{
					if (castle.ownerId != unit.ownerId)
					{
						enemies.Add(coord);
					}
				}
			}

			return enemies;
		}

		public void Spend(int cost)
		{
			serverGameManager.turnCurrency -= cost;
		}

		public bool CanAfford(int cost)
		{
			return serverGameManager.turnCurrency >= cost;
		}
	}
}