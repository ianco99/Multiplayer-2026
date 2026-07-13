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
			RefreshHighlights();

			if (serverGameManager.currentTurn != NetworkService.MyClientId)
				return;

			if (Input.GetMouseButtonDown(0))
				HandleClick((int)InteractionMode.Move);
			else if (Input.GetMouseButtonDown(1))
				HandleClick((int)InteractionMode.Attack);
			else if (Input.GetMouseButtonDown(2))
				HandleClick((int)InteractionMode.Create);

			if (Input.GetKeyDown(KeyCode.Space))
				NetworkService.MouseGridInputPacket((int)InteractionMode.EndTurn, 0, 0);
		}

		private void RefreshHighlights()
		{
			if (serverInputManager.selectedMode == (int)InteractionMode.None)
			{
				ClearHighlights();
				return;
			}

			Vector2Int selected =
				new Vector2Int(serverInputManager.selectedCoordX, serverInputManager.selectedCoordY);

			if (serverInputManager.selectedMode == (int)InteractionMode.Attack)
				Highlight(serverMapManager.GetAttackableEnemies(selected, serverGameManager.currentTurn),
					attackMaterial);
			else if (serverInputManager.selectedMode == (int)InteractionMode.Create)
				Highlight(serverMapManager.GetLocalAvailableMoves(selected), createMaterial);
			else
				Highlight(serverMapManager.GetLocalAvailableMoves(selected), moveMaterial);
		}

		private void HandleClick(int click)
		{
			Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

			if (!Physics.Raycast(ray, out RaycastHit hit))
				return;

			ServerUnitModel hitUnit = hit.collider.GetComponentInParent<ServerUnitModel>();
			ServerCastleModel hitCastle = hit.collider.GetComponentInParent<ServerCastleModel>();

			Vector2Int clickPos;

			if (hitUnit != null)
				clickPos = new Vector2Int(hitUnit.x, hitUnit.y);
			else if (hitCastle != null)
				clickPos = new Vector2Int(hitCastle.x, hitCastle.y);
			else
				clickPos = serverMapManager.WorldToGrid(hit.collider.transform.position);

			Debug.LogError("Sending click " + click + " on " + clickPos);

			NetworkService.MouseGridInputPacket(click, clickPos.x, clickPos.y);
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
