using Game.Model;
using Game.Net;
using Game.Simulation;
using UnityEngine;

namespace Game.View
{
    public sealed class BoardInputController : MonoBehaviour
    {
        [SerializeField] private MatchDirector matchDirector;
        [SerializeField] private Camera boardCamera;
        [SerializeField] private LayerMask boardLayerMask;

        public int SelectedUnitSlot { get; private set; } = -1;

        private InteractionMode mode = InteractionMode.Move;

        public void SetMode(InteractionMode newMode)
        {
            mode = newMode;
        }

        private void Update()
        {
            if (matchDirector.Model == null || !matchDirector.IsMatchReady || !matchDirector.IsMyTurn)
                return;

            if (!Input.GetMouseButtonDown(0))
                return;

            if (!TryRaycastToGrid(out int cellX, out int cellY))
                return;

            HandleClick(cellX, cellY);
        }

        private bool TryRaycastToGrid(out int cellX, out int cellY)
        {
            cellX = 0;
            cellY = 0;

            Ray ray = boardCamera.ScreenPointToRay(Input.mousePosition);

            if (!Physics.Raycast(ray, out RaycastHit hit, 200f, boardLayerMask))
                return false;

            cellX = Mathf.RoundToInt(hit.point.x);
            cellY = Mathf.RoundToInt(hit.point.z);

            return GridMath.IsInsideMap(cellX, cellY);
        }

        private void HandleClick(int cellX, int cellY)
        {
            GameModel model = matchDirector.Model;

            if (model.TryGetUnitAt(cellX, cellY, out int clickedUnitSlot)
                && model.units[clickedUnitSlot].factionId == matchDirector.LocalFaction)
            {
                SelectedUnitSlot = clickedUnitSlot;
                return;
            }

            if (SelectedUnitSlot < 0)
                return;

            GameCommand command = BuildCommand(model, cellX, cellY);
            matchDirector.SubmitCommand(command, out string reason);
        }

        private GameCommand BuildCommand(GameModel model, int cellX, int cellY)
        {
            bool targetIsEnemyUnit = model.TryGetUnitAt(cellX, cellY, out int targetUnitSlot)
                && model.units[targetUnitSlot].factionId != matchDirector.LocalFaction;

            bool targetIsEnemyCastle = model.TryGetCastleAt(cellX, cellY, out int targetCastleSlot)
                && model.castles[targetCastleSlot].factionId != matchDirector.LocalFaction;

            if (targetIsEnemyUnit || targetIsEnemyCastle)
                return GameCommand.AttackCommand(SelectedUnitSlot, cellX, cellY);

            if (mode == InteractionMode.Create)
                return GameCommand.CreateCommand(SelectedUnitSlot, cellX, cellY);

            return GameCommand.MoveCommand(SelectedUnitSlot, cellX, cellY);
        }
    }
}
