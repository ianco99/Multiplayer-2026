using System;
using System.Collections.Generic;
using Game.Model;
using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;
using UnityEngine;

namespace Game.ServerAuth
{
	public class ClientInputManager : MonoBehaviour
	{
		NetworkService NetworkService => ServiceProvider.Instance.GetService<NetworkService>();
		
		[SerializeField] private ServerGameManager serverGameManager;
		[SerializeField] private ServerInputManager serverInputManager;
		[SerializeField] private ServerMapManager serverMapManager;
		[SerializeField] private Material moveMaterial;
		[SerializeField] private Material createMaterial;
		[SerializeField] private Material attackMaterial;

		private readonly List<Cell> highlightedCells = new List<Cell>();

		private void Update()
		{
			if (serverInputManager.selectedMode != (int)InteractionMode.None)
			{
				if (serverInputManager.selectedMode == (int)InteractionMode.Attack)
				{
					Highlight(GetAttackableEnemies(new Vector2Int(serverInputManager.selectedCoordX, serverInputManager.selectedCoordY), serverGameManager.currentTurn), attackMaterial);
				}
				else if (serverInputManager.selectedMode == (int)InteractionMode.Create)
					Highlight(serverMapManager.GetLocalAvailableMoves(new Vector2Int(serverInputManager.selectedCoordX, serverInputManager.selectedCoordY)), createMaterial);
				else
					Highlight(serverMapManager.GetLocalAvailableMoves(new Vector2Int(serverInputManager.selectedCoordX, serverInputManager.selectedCoordY)), moveMaterial);
			}

			if (serverGameManager.currentTurn != NetworkService.MyClientId)
				return;
			
			if (Input.GetMouseButtonDown(0))
				HandleClick(0);
			else if (Input.GetMouseButtonDown(1))
				HandleClick(2);
			else if (Input.GetMouseButtonDown(2))
				HandleClick(1);
		}

		private void HandleClick(int click)
		{
			Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
			if (!Physics.Raycast(ray, out RaycastHit hit))
			{
				return;
			}

			ServerUnitModel hitUnit = hit.collider.GetComponentInParent<ServerUnitModel>();

			if (hitUnit != null)
			{
				Vector2Int clickPos = serverMapManager.WorldToGrid(hit.collider.transform.position);
				Debug.LogError("Sending click");
				NetworkService.MouseGridInputPacket(click, clickPos.x, clickPos.y);
				return;
			}

			CastleModel hitCastle = hit.collider.GetComponentInParent<CastleModel>();

			if (hitCastle != null)
			{
				Vector2Int clickPos = serverMapManager.WorldToGrid(hit.collider.transform.position);
				Debug.LogError("Sending click");
				NetworkService.MouseGridInputPacket(click, clickPos.x, clickPos.y);
				return;
			}
		}

		private void Highlight(List<Vector2Int> coords, Material material)
		{
			if (serverMapManager.cells == null) return;
			ClearHighlights();

			for (int i = 0; i < coords.Count; i++)
			{
				Cell cell = serverMapManager.cells[coords[i].x][coords[i].y];
				cell.Renderer.sharedMaterial = material;
				highlightedCells.Add(cell);
			}
		}

		public List<Vector2Int> GetAttackableEnemies(Vector2Int unit, int currentTurn)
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
					if (occupant.ownerId != currentTurn)
					{
						enemies.Add(coord);
					}
				}
				else if (placeable is CastleModel castle)
				{
					if (castle.ownerId != currentTurn)
					{
						enemies.Add(coord);
					}
				}
			}

			return enemies;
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
}