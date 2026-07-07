using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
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
	public int Width;
	public int Height;
	[SerializeField] private Material blackMaterial;
	[SerializeField] private Material whiteMaterial;
	[SerializeField] private Material highlightMaterial;
	private Cell[,] cells;
	private readonly List<Cell> highlightedCells = new List<Cell>();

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
		if (Input.GetMouseButtonDown(0))
		{
			Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
			if (Physics.Raycast(ray, out RaycastHit hit))
			{
				UnitModel unit = hit.collider.GetComponentInParent<UnitModel>();
				if (unit != null)
				{
					HighlightMoves(unit);
				}
				else
				{
					ClearHighlights();
				}
			}
			else
			{
				ClearHighlights();
			}
		}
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

	public void HighlightMoves(UnitModel unit)
	{
		ClearHighlights();

		List<Vector2Int> moves = GetAvailableMoves(unit);
		for (int i = 0; i < moves.Count; i++)
		{
			Cell cell = cells[moves[i].x, moves[i].y];
			cell.Renderer.sharedMaterial = highlightMaterial;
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
}
