using Game.Model;
using UnityEngine;

namespace Game.View
{
    public sealed class CastleView : MonoBehaviour
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private TextMesh hpLabel;

        public int CastleIndex { get; private set; }
    }
}
