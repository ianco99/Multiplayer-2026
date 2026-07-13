using System.Collections.Generic;
using Game.Model;
using Game.Simulation;
using ianco99.ToolBox.Events;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using NetBanana.Events;
using NetBanana.Reflection;
using UnityEngine;

public class Cell
{
	public Vector2Int Coord;
	public IPlaceable Occupant;
	public MeshRenderer Renderer;
	public Material BaseMaterial;

	public bool IsOccupied => Occupant != null;
}

public class MapManager : MonoBehaviour
{
	private NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
	private EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
	

	public int Width;
	public int Height;
	
	[SerializeField] private Material blackMaterial;
	[SerializeField] private Material whiteMaterial;

	[SerializeField] private GameManager gameManager;
	[Net(10010)] public Cell[,] cells;

	void Awake()
	{
		Width = GameRules.MapSize;
		Height = GameRules.MapSize;

		cells = new Cell[Width, Height];
		
		if(NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative)
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);
			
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

	public bool InBounds(Vector2Int coord)
	{
		return coord.x >= 0 && coord.x < Width && coord.y >= 0 && coord.y < Height;
	}

	public bool IsOccupied(Vector2Int coord)
	{
		return InBounds(coord) && cells[coord.x, coord.y].IsOccupied;
	}

	public IPlaceable GetOccupant(Vector2Int coord)
	{
		return InBounds(coord) ? cells[coord.x, coord.y].Occupant : null;
	}

	public bool TryGetCoord(IPlaceable occupant, out Vector2Int coord)
	{
		for (int x = 0; x < Width; x++)
		for (int y = 0; y < Height; y++)
		{
			if (ReferenceEquals(cells[x, y].Occupant, occupant))
			{
				coord = new Vector2Int(x, y);
				return true;
			}
		}

		coord = default;
		return false;
	}

	public bool PlaceOccupant(IPlaceable occupant, Vector2Int coord)
	{
		if(NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative && !NetworkService.IsServer)
			return false;
		
		if (occupant == null || !InBounds(coord) || IsOccupied(coord)) return false;

		cells[coord.x, coord.y].Occupant = occupant;
		occupant.SetX(coord.x);
		occupant.SetY(coord.y);
		return true;
	}

	public void RemoveOccupant(Vector2Int coord)
	{
		if(NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative && !NetworkService.IsServer)
			return;
		
		if (!InBounds(coord)) return;
		cells[coord.x, coord.y].Occupant = null;
	}

	public bool MoveOccupant(IPlaceable occupant, Vector2Int to)
	{
		if(NetworkService.AuthorityMode == NetworkAuthorityMode.ServerAuthoritative && !NetworkService.IsServer)
			return false;
		
		if (occupant == null || !InBounds(to) || IsOccupied(to)) return false;

		if (TryGetCoord(occupant, out Vector2Int from))
			RemoveOccupant(from);

		return PlaceOccupant(occupant, to);
	}






}
