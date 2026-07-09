using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

public class Cell
{
	public Vector2Int Coord;
	public UnitModel Occupant;
	public MeshRenderer Renderer;
	public Material BaseMaterial;

	public bool IsOccupied => Occupant != null;
}

public class MapManager : MonoBehaviour
{
	private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
	
	private enum InteractionMode { None, Move, Attack, Create }

	public int Width;
	public int Height;
	[SerializeField] private Material blackMaterial;
	[SerializeField] private Material whiteMaterial;
	[SerializeField] private Material moveMaterial;
	[SerializeField] private Material attackMaterial;
	[SerializeField] private Material createMaterial;
	[SerializeField] private GameManager gameManager;
	private const int AttackDamage = 25;
	private Cell[,] cells;
	private readonly List<Cell> highlightedCells = new List<Cell>();
	private UnitModel selectedUnit;
	private InteractionMode currentMode = InteractionMode.None;

	void Awake()
	{
		Width = GameRules.MapSize;
		Height = GameRules.MapSize;

		cells = new Cell[Width, Height];
		for (int x = 0; x < Width; x++)
		for (int y = 0; y < Height; y++)
		{
			Cell cell = new Cell { Coord = new Vector2Int(x, y) };

			GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
			cube.transform.SetParent(transform);
			cube.transform.position = GridToWorld(new Vector2Int(x, y));

			Material tileMaterial = (x + y) % 2 == 0 ? blackMaterial : whiteMaterial;

			MeshRenderer cubeRenderer = cube.GetComponent<MeshRenderer>();
			cubeRenderer.sharedMaterial = tileMaterial;
			cell.Renderer = cubeRenderer;
			cell.BaseMaterial = tileMaterial;

			cells[x, y] = cell;
		}
	}

	public Vector2Int WorldToGrid(Vector3 worldPosition)
	{
		return new Vector2Int(Mathf.RoundToInt(worldPosition.x) + Width / 2, Mathf.RoundToInt(worldPosition.z) + Height / 2);
	}

	public Vector3 GridToWorld(Vector2Int coord)
	{
		return new Vector3(coord.x - Width / 2, 0f, coord.y - Height / 2);
	}

	void Update()
	{
		if (gameManager.currentTurn != NetworkService.MyClientId)
			return;

		if (Input.GetMouseButtonDown(0))
			HandleClick(InteractionMode.Move);
		else if (Input.GetMouseButtonDown(1))
			HandleClick(InteractionMode.Attack);
		else if (Input.GetMouseButtonDown(2))
			HandleClick(InteractionMode.Create);
		
		if(Input.GetKeyDown(KeyCode.Space))
			gameManager.ChangeTurn();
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

		if (selectedUnit != null && currentMode == mode && TryResolveTarget(mode, hit, hitUnit, out Vector2Int target))
		{
			Execute(mode, target);
			ClearSelection();
			return;
		}

		if (hitUnit != null && hitUnit.ownerId == NetworkService.MyClientId && gameManager.CanAfford(CostFor(mode)))
			Select(hitUnit, mode);
		else
			ClearSelection();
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

		target = WorldToGrid(hit.collider.transform.position);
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
			Highlight(GetAttackableEnemies(unit), attackMaterial);
		else if (mode == InteractionMode.Create)
			Highlight(GetAvailableMoves(unit), createMaterial);
		else
			Highlight(GetAvailableMoves(unit), moveMaterial);
	}

	private void Execute(InteractionMode mode, Vector2Int coord)
	{
		if (mode == InteractionMode.Attack)
		{
			UnitModel target = GetOccupant(coord);
			if (target == null) return;

			target.hp -= AttackDamage;
			if (!target.IsAlive)
			{
				RemoveUnit(coord);
				Destroy(target.gameObject);
			}

			gameManager.Spend(GameRules.AttackCost);
			return;
		}

		if (mode == InteractionMode.Create)
		{
			Vector3 spawnWorld = GridToWorld(coord);
			spawnWorld.y = selectedUnit.transform.position.y;
			NetworkService.SpawnRequestPacket(1, GameManager.GetNumerics(spawnWorld),
				GameManager.GetNumerics(Quaternion.identity));

			gameManager.Spend(GameRules.CreateCost);
			return;
		}

		Vector2Int from = new Vector2Int(selectedUnit.x, selectedUnit.y);
		if (!MoveUnit(from, coord)) return;

		Vector3 world = GridToWorld(coord);
		selectedUnit.transform.position = new Vector3(world.x, selectedUnit.transform.position.y, world.z);

		gameManager.Spend(GameRules.MoveCost);
	}

	public bool InBounds(Vector2Int coord)
	{
		return coord.x >= 0 && coord.x < Width && coord.y >= 0 && coord.y < Height;
	}

	public bool IsOccupied(Vector2Int coord)
	{
		return InBounds(coord) && cells[coord.x, coord.y].IsOccupied;
	}

	public UnitModel GetOccupant(Vector2Int coord)
	{
		return InBounds(coord) ? cells[coord.x, coord.y].Occupant : null;
	}

	public bool PlaceUnit(UnitModel unit, Vector2Int coord)
	{
		if (!InBounds(coord) || IsOccupied(coord)) return false;
		cells[coord.x, coord.y].Occupant = unit;
		unit.x = coord.x;
		unit.y = coord.y;
		return true;
	}

	public void RemoveUnit(Vector2Int coord)
	{
		if (!InBounds(coord)) return;
		cells[coord.x, coord.y].Occupant = null;
	}

	public bool MoveUnit(Vector2Int from, Vector2Int to)
	{
		if (!InBounds(to) || IsOccupied(to)) return false;
		UnitModel unit = GetOccupant(from);
		if (unit == null) return false;
		RemoveUnit(from);
		PlaceUnit(unit, to);
		return true;
	}

	public List<Vector2Int> GetAvailableMoves(UnitModel unit)
	{
		List<Vector2Int> moves = new List<Vector2Int>();

		for (int dx = -1; dx <= 1; dx++)
		for (int dy = -1; dy <= 1; dy++)
		{
			if (dx == 0 && dy == 0) continue;

			Vector2Int coord = new Vector2Int(unit.x + dx, unit.y + dy);
			if (InBounds(coord) && !IsOccupied(coord))
			{
				moves.Add(coord);
			}
		}

		return moves;
	}

	public List<Vector2Int> GetAttackableEnemies(UnitModel unit)
	{
		List<Vector2Int> enemies = new List<Vector2Int>();

		for (int dx = -1; dx <= 1; dx++)
		for (int dy = -1; dy <= 1; dy++)
		{
			if (dx == 0 && dy == 0) continue;

			Vector2Int coord = new Vector2Int(unit.x + dx, unit.y + dy);
			if (!InBounds(coord) || !IsOccupied(coord)) continue;

			UnitModel occupant = GetOccupant(coord);
			if (occupant != null && occupant.ownerId != unit.ownerId)
			{
				enemies.Add(coord);
			}
		}

		return enemies;
	}

	private void Highlight(List<Vector2Int> coords, Material material)
	{
		ClearHighlights();

		for (int i = 0; i < coords.Count; i++)
		{
			Cell cell = cells[coords[i].x, coords[i].y];
			cell.Renderer.sharedMaterial = material;
			highlightedCells.Add(cell);
		}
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
		currentMode = InteractionMode.None;
	}
}
