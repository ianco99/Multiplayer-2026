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

		private bool HasSelection => selectedMode != (int)InteractionMode.None;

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

			if (interactionMode == InteractionMode.EndTurn)
			{
				Debug.LogError("Ending turn of client " + callback.packet.clientId);
				EndTurn();
				return;
			}

			if (!CanAfford(CostFor(interactionMode)))
			{
				Debug.LogError($"Could not afford {interactionMode}");
				return;
			}

			Debug.LogError($"Could afford {interactionMode}");

			Vector2Int target = new Vector2Int(callback.message.mouseWorldPosX, callback.message.mouseWorldPosY);

			if (HasSelection && selectedMode == callback.message.mouseClick &&
			    TryExecuteOnSelection(interactionMode, target, callback.packet.clientId))
				return;

			Select(target, interactionMode, callback.packet.clientId);
		}

		private bool TryExecuteOnSelection(InteractionMode mode, Vector2Int target, int factionId)
		{
			ServerUnitModel actingUnit =
				serverMapManager.GetOccupant(new Vector2Int(selectedCoordX, selectedCoordY)) as ServerUnitModel;

			if (actingUnit == null || actingUnit.factionId != factionId)
			{
				Debug.LogError("No acting unit on the selected cell");
				return false;
			}

			if (!IsLegalTarget(actingUnit, mode, target))
			{
				Debug.LogError($"Illegal {mode} target {target}");
				return false;
			}

			Debug.LogError($"Executing {mode} on {target}");

			Execute(actingUnit, mode, target);
			ClearSelection();

			return true;
		}

		private void Select(Vector2Int coord, InteractionMode mode, int factionId)
		{
			IPlaceable occupant = serverMapManager.GetOccupant(coord);

			if (occupant is ServerUnitModel unit && unit.factionId == factionId)
			{
				Debug.LogError($"Selecting unit of faction {unit.factionId} at {coord} for {mode}");

				selectedCoordX = coord.x;
				selectedCoordY = coord.y;
				selectedMode = (int)mode;
				return;
			}

			Debug.LogError("Nothing selectable at " + coord);

			ClearSelection();
		}

		private void ClearSelection()
		{
			selectedCoordX = 0;
			selectedCoordY = 0;
			selectedMode = (int)InteractionMode.None;
		}

		private void EndTurn()
		{
			ClearSelection();
			serverGameManager.ChangeTurn();
		}

		private void Execute(ServerUnitModel unit, InteractionMode mode, Vector2Int coord)
		{
			if (mode == InteractionMode.Attack)
			{
				IPlaceable occupant = serverMapManager.GetOccupant(coord);

				if (occupant is ServerUnitModel unitTarget)
				{
					unit.Attack(unitTarget);
					Spend(GameRules.AttackCost);
				}
				else if (occupant is ServerCastleModel castleTarget)
				{
					unit.Attack(castleTarget);
					Spend(GameRules.AttackCost);
				}

				return;
			}

			if (mode == InteractionMode.Create)
			{
				Vector3 spawnWorld = serverMapManager.GridToWorld(coord);
				spawnWorld.y = unit.transform.position.y;

				serverGameManager.SpawnUnit(unit.factionId, spawnWorld);

				Spend(GameRules.CreateCost);
				return;
			}

			if (serverMapManager.IsOccupied(coord)) return;

			unit.Move(coord);

			Spend(GameRules.MoveCost);
		}

		private int CostFor(InteractionMode mode)
		{
			if (mode == InteractionMode.Attack) return GameRules.AttackCost;
			if (mode == InteractionMode.Create) return GameRules.CreateCost;
			return GameRules.MoveCost;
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
			return serverMapManager.GetAttackableEnemies(new Vector2Int(unit.x, unit.y), unit.factionId);
		}

		public void Spend(int cost)
		{
			serverGameManager.turnCurrency -= cost;

			Debug.LogError("Spent " + cost + ", remaining " + serverGameManager.turnCurrency);

			if (serverGameManager.turnCurrency <= 0)
				EndTurn();
		}

		public bool CanAfford(int cost)
		{
			return serverGameManager.turnCurrency >= cost;
		}
	}
}
