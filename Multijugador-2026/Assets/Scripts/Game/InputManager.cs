using System;
using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Messages.ArchitecturalTypes;
using NetBanana.Reflection;
using UnityEngine;

namespace Game
{
	public class InputManager : MonoBehaviour
	{
		private enum InteractionMode
		{
			None = -1,
			Move = 0,
			Create = 1,
			Attack = 2,
			EndTurn = 3
		}

		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		[SerializeField] private Material moveMaterial;
		[SerializeField] private Material createMaterial;
		[SerializeField] private Material attackMaterial;
		[SerializeField] private GameManager gameManager;
		[SerializeField] private MapManager mapManager;

		private readonly List<Cell> highlightedCells = new List<Cell>();

		private const int AttackDamage = 25;

		private InteractionMode currentMode = InteractionMode.None;
		private UnitModel selectedUnit;
		private CastleModel selectedCastle;
		private bool changedTurn = false;
		private int owner = -1;

		public int turnCurrency = 8;
		[Net(10)] public int currentTurnCurrency = 0;

		private bool IsServerAuthoritative =>
			NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative;

		private bool DrivesSimulation => NetworkService.CanOriginateSync(owner);

		private bool HasLocalInput => owner == NetworkService.MyClientId;

		public void SetUpNetwork(int owner)
		{
			this.owner = owner;
			EventBus.Raise<StartRootEvent>(GetType(), this, owner);

			if (NetworkService.IsServer && IsServerAuthoritative)
			{
				EventBus.Subscribe<ProcessPacketEvent<NetMouseGridInput>>(HandleMouseClientInput);
			}
		}

		private void HandleMouseClientInput(in ProcessPacketEvent<NetMouseGridInput> callback)
		{
			if (callback.packet.clientId != owner)
				return;

			if (gameManager.currentTurn != owner)
				return;

			InteractionMode mode = (InteractionMode)callback.message.mouseClick;

			if (mode == InteractionMode.EndTurn)
			{
				Spend(currentTurnCurrency);
				return;
			}

			if (!CanAfford(CostFor(mode)))
				return;

			Vector2Int origin = new Vector2Int(callback.message.originX, callback.message.originY);
			Vector2Int target = new Vector2Int(callback.message.mouseWorldPosX, callback.message.mouseWorldPosY);

			UnitModel actingUnit = mapManager.GetOccupant(origin) as UnitModel;

			if (actingUnit == null || actingUnit.ownerId != owner)
				return;

			if (!IsLegalTarget(actingUnit, mode, target))
				return;

			Execute(actingUnit, mode, target);
		}

		private void Update()
		{
			if (gameManager.currentTurn != owner)
			{
				changedTurn = false;
				return;
			}

			if (gameManager.changeTurnFlag == true)
			{
				if (DrivesSimulation)
					currentTurnCurrency = turnCurrency;

				changedTurn = true;
				return;
			}

			if (!HasLocalInput)
				return;

			if (Input.GetMouseButtonDown(0))
				HandleClick(InteractionMode.Move);
			else if (Input.GetMouseButtonDown(1))
				HandleClick(InteractionMode.Attack);
			else if (Input.GetMouseButtonDown(2))
				HandleClick(InteractionMode.Create);

			if (Input.GetKeyDown(KeyCode.Space))
				EndTurn();
		}

		private void EndTurn()
		{
			if (IsServerAuthoritative)
			{
				NetworkService.MouseGridInputPacket((int)InteractionMode.EndTurn, 0, 0, 0, 0);
				return;
			}

			Spend(currentTurnCurrency);
		}

		private void HandleClick(InteractionMode mode)
		{
			Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
			if (!Physics.Raycast(ray, out RaycastHit hit))
			{
				ClearSelection();
				return;
			}

			UnitModel hitUnit = hit.collider.GetComponentInParent<UnitModel>();

			if (selectedUnit != null && currentMode == mode &&
			    TryResolveTarget(mode, hit, hitUnit, out Vector2Int target))
			{
				Submit(mode, target);

				ClearSelection();
				return;
			}

			CastleModel hitCastle = hit.collider.GetComponentInParent<CastleModel>();

			if (selectedUnit != null && currentMode == mode &&
			    TryResolveTarget(mode, hit, hitCastle, out Vector2Int targetCastle))
			{
				Submit(mode, targetCastle);

				ClearSelection();
			}

			if (hitUnit != null && hitUnit.ownerId == NetworkService.MyClientId && CanAfford(CostFor(mode)))
				Select(hitUnit, mode);
			else
				ClearSelection();
		}

		private void Submit(InteractionMode mode, Vector2Int target)
		{
			if (IsServerAuthoritative)
			{
				NetworkService.MouseGridInputPacket((int)mode, selectedUnit.x, selectedUnit.y, target.x, target.y);
				return;
			}

			Execute(selectedUnit, mode, target);
		}

		private bool TryResolveTarget(InteractionMode mode, RaycastHit hit, UnitModel hitUnit, out Vector2Int target)
		{
			if (mode == InteractionMode.Attack)
			{
				if (hitUnit != null && hitUnit.ownerId != NetworkService.MyClientId)
				{
					target = new Vector2Int(hitUnit.x, hitUnit.y);
					return IsHighlighted(target);
				}

				target = default;
				return false;
			}

			if (hitUnit != null)
			{
				target = default;
				return false;
			}

			target = mapManager.WorldToGrid(hit.collider.transform.position);
			return IsHighlighted(target);
		}

		private bool TryResolveTarget(InteractionMode mode, RaycastHit hit, CastleModel hitCastle,
			out Vector2Int target)
		{
			if (mode == InteractionMode.Attack)
			{
				if (hitCastle != null && hitCastle.ownerId != NetworkService.MyClientId)
				{
					target = new Vector2Int(hitCastle.x, hitCastle.y);
					return IsHighlighted(target);
				}

				target = default;
				return false;
			}

			if (hitCastle != null)
			{
				target = default;
				return false;
			}

			target = mapManager.WorldToGrid(hit.collider.transform.position);
			return IsHighlighted(target);
		}

		private bool IsHighlighted(Vector2Int coord)
		{
			foreach (Cell cell in highlightedCells)
			{
				if (cell.Coord == coord)
					return true;
			}

			return false;
		}

		private bool IsLegalTarget(UnitModel unit, InteractionMode mode, Vector2Int target)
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

			List<Vector2Int> moves = mapManager.GetAvailableMoves(unit);

			for (int i = 0; i < moves.Count; i++)
			{
				if (moves[i] == target)
					return true;
			}

			return false;
		}

		private int CostFor(InteractionMode mode)
		{
			if (mode == InteractionMode.Attack) return GameRules.AttackCost;
			if (mode == InteractionMode.Create) return GameRules.CreateCost;
			return GameRules.MoveCost;
		}

		private void Select(UnitModel unit, InteractionMode mode)
		{
			selectedUnit = unit;
			currentMode = mode;

			if (mode == InteractionMode.Attack)
			{
				Highlight(GetAttackableEnemies(unit), attackMaterial);
			}
			else if (mode == InteractionMode.Create)
				Highlight(mapManager.GetAvailableMoves(unit), createMaterial);
			else
				Highlight(mapManager.GetAvailableMoves(unit), moveMaterial);
		}

		private void Execute(UnitModel unit, InteractionMode mode, Vector2Int coord)
		{
			if (mode == InteractionMode.Attack)
			{
				IPlaceable occupant = mapManager.GetOccupant(coord);

				if (occupant is UnitModel unitTarget)
				{
					unit.Attack(unitTarget);
					Spend(GameRules.AttackCost);
				}
				else if (occupant is CastleModel castleTarget)
				{
					unit.Attack(castleTarget);
					Spend(GameRules.AttackCost);
				}

				return;
			}

			if (mode == InteractionMode.Create)
			{
				Vector3 spawnWorld = mapManager.GridToWorld(coord);
				spawnWorld.y = unit.transform.position.y;

				if (NetworkService.IsServer)
				{
					NetworkService.ServerSpawn(1, owner, GameManager.GetNumerics(spawnWorld),
						GameManager.GetNumerics(Quaternion.identity));
				}
				else
				{
					NetworkService.SpawnRequestPacket(1, GameManager.GetNumerics(spawnWorld),
						GameManager.GetNumerics(Quaternion.identity));
				}

				Spend(GameRules.CreateCost);
				return;
			}

			if (mapManager.IsOccupied(coord)) return;

			unit.Move(coord);

			Spend(GameRules.MoveCost);
		}

		public List<Vector2Int> GetAttackableEnemies(UnitModel unit)
		{
			List<Vector2Int> enemies = new List<Vector2Int>();

			for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0) continue;

				Vector2Int coord = new Vector2Int(unit.x + dx, unit.y + dy);
				if (!mapManager.InBounds(coord) || !mapManager.IsOccupied(coord)) continue;

				IPlaceable placeable = mapManager.GetOccupant(coord);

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

		private void Highlight(List<Vector2Int> coords, Material material)
		{
			ClearHighlights();

			for (int i = 0; i < coords.Count; i++)
			{
				Cell cell = mapManager.cells[coords[i].x, coords[i].y];
				cell.Renderer.sharedMaterial = material;
				highlightedCells.Add(cell);
			}
		}

		public bool CanAfford(int cost)
		{
			return currentTurnCurrency >= cost;
		}

		public void Spend(int cost)
		{
			currentTurnCurrency -= cost;
		}


		public void ClearHighlights()
		{
			foreach (Cell cell in highlightedCells)
			{
				cell.Renderer.sharedMaterial = cell.BaseMaterial;
			}

			highlightedCells.Clear();
		}

		private void ClearSelection()
		{
			ClearHighlights();
			selectedUnit = null;
			selectedCastle = null;
			currentMode = InteractionMode.None;
		}
	}
}
