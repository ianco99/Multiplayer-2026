using Game.Model;
using UnityEngine;

namespace Game.View
{
    public sealed class CastleView : MonoBehaviour
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private TextMesh hpLabel;

        public int CastleIndex { get; private set; }

        public void Bind(int castleIndex, GameView gameView)
        {
            CastleIndex = castleIndex;
            bodyRenderer.sharedMaterial = gameView.GetFactionMaterial(castleIndex);
        }

        public void Refresh(CastleModel castle)
        {
            if (hpLabel != null)
                hpLabel.text = castle.hp.ToString();
        }
    }
}
