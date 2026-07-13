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
	public class ServerMapManager : MonoBehaviour
	{
		public const int EmptyCell = -1;

		public int Width;
		public int Height;

		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();

		[SerializeField] private Material blackMaterial;
		[SerializeField] private Material whiteMaterial;

		[SerializeField] private ServerGameManager serverGameManager;

		public Dictionary<int, List<Cell>> cells;

		[Net(10011)] public int[,] factionGrid;

		private void Awake()
		{
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(GameStartedHandle);
		}

		private void GameStartedHandle(in ProcessPacketEvent<NetGameStart> callback)
		{
			SetMap();

			EventBus.Raise<StartRootEvent>(GetType(), this, -1);
		}

		private void SetMap()
		{
			Width = GameRules.MapSize;
			Height = GameRules.MapSize;

			cells = new Dictionary<int, List<Cell>>();
			factionGrid = new int[Width, Height];

			for (int x = 0; x < Width; x++)
			{
				cells.Add(x, new List<Cell>());

				for (int y = 0; y < Height; y++)
				{
					cells[x].Add(null);
					factionGrid[x, y] = EmptyCell;
				}
			}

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

				cells[x][y] = cell;
			}
		}

		private void Update()
		{
			if (cells == null || !GameSession.bootstrappedSession)
				return;

			RefreshOccupants();
		}

		private void RefreshOccupants()
		{
			for (int x = 0; x < Width; x++)
			for (int y = 0; y < Height; y++)
			{
				cells[x][y].Occupant = null;
				factionGrid[x, y] = EmptyCell;
			}

			ServerUnitModel[] units = FindObjectsByType<ServerUnitModel>(FindObjectsSortMode.None);

			for (int i = 0; i < units.Length; i++)
			{
				Vector2Int coord = new Vector2Int(units[i].x, units[i].y);

				if (!InBounds(coord)) continue;

				cells[coord.x][coord.y].Occupant = units[i];
				factionGrid[coord.x, coord.y] = units[i].factionId;
			}

			ServerCastleModel[] castles = FindObjectsByType<ServerCastleModel>(FindObjectsSortMode.None);

			for (int i = 0; i < castles.Length; i++)
			{
				Vector2Int coord = new Vector2Int(castles[i].x, castles[i].y);

				if (!InBounds(coord)) continue;

				cells[coord.x][coord.y].Occupant = castles[i];
				factionGrid[coord.x, coord.y] = castles[i].factionId;
			}
		}

		public bool InBounds(Vector2Int coord)
		{
			return coord.x >= 0 && coord.x < Width && coord.y >= 0 && coord.y < Height;
		}

		public bool IsOccupied(Vector2Int coord)
		{
			return GetFaction(coord) != EmptyCell;
		}

		public int GetFaction(Vector2Int coord)
		{
			if (factionGrid == null || !InBounds(coord))
				return EmptyCell;

			return factionGrid[coord.x, coord.y];
		}

		public IPlaceable GetOccupant(Vector2Int coord)
		{
			if (cells == null || !InBounds(coord))
				return null;

			return cells[coord.x][coord.y].Occupant;
		}

		public List<Vector2Int> GetAvailableMoves(ServerUnitModel unit)
		{
			return GetLocalAvailableMoves(new Vector2Int(unit.x, unit.y));
		}

		public List<Vector2Int> GetLocalAvailableMoves(Vector2Int unit)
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

		public List<Vector2Int> GetAttackableEnemies(Vector2Int origin, int factionId)
		{
			List<Vector2Int> enemies = new List<Vector2Int>();

			for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0) continue;

				Vector2Int coord = new Vector2Int(origin.x + dx, origin.y + dy);

				int occupantFaction = GetFaction(coord);

				if (occupantFaction != EmptyCell && occupantFaction != factionId)
				{
					enemies.Add(coord);
				}
			}

			return enemies;
		}

		public bool TryGetCoord(IPlaceable occupant, out Vector2Int coord)
		{
			for (int x = 0; x < Width; x++)
			for (int y = 0; y < Height; y++)
			{
				if (ReferenceEquals(cells[x][y].Occupant, occupant))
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
			if (occupant == null || !InBounds(coord) || IsOccupied(coord)) return false;

			cells[coord.x][coord.y].Occupant = occupant;
			factionGrid[coord.x, coord.y] = FactionOf(occupant);

			occupant.SetX(coord.x);
			occupant.SetY(coord.y);
			return true;
		}

		public void RemoveOccupant(Vector2Int coord)
		{
			if (!InBounds(coord)) return;

			cells[coord.x][coord.y].Occupant = null;
			factionGrid[coord.x, coord.y] = EmptyCell;
		}

		public bool MoveOccupant(IPlaceable occupant, Vector2Int to)
		{
			if (occupant == null || !InBounds(to) || IsOccupied(to)) return false;

			if (TryGetCoord(occupant, out Vector2Int from))
				RemoveOccupant(from);

			return PlaceOccupant(occupant, to);
		}

		private static int FactionOf(IPlaceable occupant)
		{
			if (occupant is ServerUnitModel unit)
				return unit.factionId;

			if (occupant is ServerCastleModel castle)
				return castle.factionId;

			return EmptyCell;
		}

		public Vector2Int WorldToGrid(Vector3 worldPosition)
		{
			return new Vector2Int(Mathf.RoundToInt(worldPosition.x) + Width / 2,
				Mathf.RoundToInt(worldPosition.z) + Height / 2);
		}

		public Vector3 GridToWorld(Vector2Int coord)
		{
			return new Vector3(coord.x - Width / 2, 0f, coord.y - Height / 2);
		}
	}
}
