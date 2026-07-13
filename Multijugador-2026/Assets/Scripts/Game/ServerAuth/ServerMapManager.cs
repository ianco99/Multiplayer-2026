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

namespace Game.ServerAuth
{
	public class ServerMapManager : MonoBehaviour
	{
		public int Width;
		public int Height;

		EventBus EventBus => ServiceProvider.Instance.GetService<EventBus>();
		
		[SerializeField] private Material blackMaterial;
		[SerializeField] private Material whiteMaterial;

		[SerializeField] private ServerGameManager serverGameManager;
		
		[Net(10010)] public Dictionary<int,List<Cell>> cells;

		private void Awake()
		{
			EventBus.Subscribe<ProcessPacketEvent<NetGameStart>>(GameStartedHandle);
		}

		private void GameStartedHandle(in ProcessPacketEvent<NetGameStart> callback)
		{
			EventBus.Raise<StartRootEvent>(GetType(), this, -1);
			SetMap();
		}

		private void SetMap()
		{
			Width = GameRules.MapSize;
			Height = GameRules.MapSize;

			cells = new Dictionary<int, List<Cell>>();

			for (int x = 0; x < Width; x++)
			{
				cells.Add(x, new List<Cell>());
				for (int y = 0; y < Height; y++)
				{
					cells[x].Add(null);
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
		
		public bool InBounds(Vector2Int coord)
		{
			return coord.x >= 0 && coord.x < Width && coord.y >= 0 && coord.y < Height;
		}

		public bool IsOccupied(Vector2Int coord)
		{
			if(cells == null) return false;
			
			return InBounds(coord) && cells[coord.x][coord.y].IsOccupied;
		}

		public IPlaceable GetOccupant(Vector2Int coord)
		{
			return InBounds(coord) ? cells[coord.x][coord.y].Occupant : null;
		}

		public List<Vector2Int> GetAvailableMoves(ServerUnitModel unit)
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
			occupant.SetX(coord.x);
			occupant.SetY(coord.y);
			return true;
		}

		public void RemoveOccupant(Vector2Int coord)
		{
			if (!InBounds(coord)) return;
			cells[coord.x][coord.y].Occupant = null;
		}

		public bool MoveOccupant(IPlaceable occupant, Vector2Int to)
		{
			if (occupant == null || !InBounds(to) || IsOccupied(to)) return false;

			if (TryGetCoord(occupant, out Vector2Int from))
				RemoveOccupant(from);

			return PlaceOccupant(occupant, to);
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