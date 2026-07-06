using Game.Model;
using UnityEngine;

namespace Game.View
{
    public sealed class UnitView : MonoBehaviour
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private TextMesh hpLabel;

        public int SlotIndex { get; private set; }

        public void Bind(int slotIndex, int factionId, GameView gameView)
        {
            SlotIndex = slotIndex;
            bodyRenderer.sharedMaterial = gameView.GetFactionMaterial(factionId);
        }

        public void Refresh(UnitModel unit)
        {
            transform.position = GameView.GridToWorld(unit.x, unit.y);

            if (hpLabel != null)
                hpLabel.text = unit.hp.ToString();
        }
    }
}
