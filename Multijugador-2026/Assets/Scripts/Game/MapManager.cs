using Game.Model;
using UnityEngine;

public class Cell
{
	public Vector2Int Coord;
	public UnitModel Occupant;

	public bool IsOccupied => Occupant != null;
}

public class MapManager : MonoBehaviour
{
	public int Width;
	public int Height;
	private Cell[,] cells;

	void Awake()
	{
		cells = new Cell[Width, Height];
		for (int x = 0; x < Width; x++)
		for (int y = 0; y < Height; y++)
			cells[x, y] = new Cell { Coord = new Vector2Int(x, y) };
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
}