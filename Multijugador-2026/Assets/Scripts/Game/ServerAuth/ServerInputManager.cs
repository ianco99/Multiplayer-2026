using System;
using System.Collections.Generic;
using Game.Model;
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

		[Net(10001)] public Vector2Int selectedCoord;
		[Net(10002)] public InteractionMode selectedMode = InteractionMode.None;

		private void Awake()
		{
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(OnGameStart);
		}

		private void OnGameStart(in ProcessPacketEvent<NetGameStart> callback)
		{
			if (GameSession.bootstrappedSession)
			{
				EventBus.Subscribe<ProcessPacketEvent<NetMouseGridInput>>(HandleClientInteraction);
			}
		}

		private void HandleClientInteraction(in ProcessPacketEvent<NetMouseGridInput> callback)
		{
			if (callback.packet.clientId != serverGameManager.currentTurn)
				return;
			
			selectedMode = InteractionMode.None;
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

			if (selectedCoord == Vector2Int.zero)
			{
				IPlaceable occupant = serverMapManager.GetOccupant(new Vector2Int(callback.message.mouseWorldPosX,
					callback.message.mouseWorldPosY));

				if (occupant is ServerUnitModel unit)
				{
					if (unit.ownerId == callback.packet.clientId)
					{
						selectedCoord = new Vector2Int(callback.message.mouseWorldPosX,
							callback.message.mouseWorldPosY);
						selectedMode = (InteractionMode)callback.message.mouseClick;
					}
				}
			}
			else
			{
				Vector2Int target =
					new Vector2Int(callback.message.mouseWorldPosX, callback.message.mouseWorldPosY);

				ServerUnitModel actingUnit = serverMapManager.GetOccupant(selectedCoord) as ServerUnitModel;

				if (actingUnit == null || actingUnit.ownerId != callback.packet.clientId)
					return;

				if (!IsLegalTarget(actingUnit, interactionMode, target))
					return;

				Execute(actingUnit, interactionMode, target);
			}
		}

		private void Execute(ServerUnitModel unit, InteractionMode mode, Vector2Int coord)
		{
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

		public bool CanAfford(int cost)
		{
			return serverGameManager.turnCurrency >= cost;
		}
	}
}