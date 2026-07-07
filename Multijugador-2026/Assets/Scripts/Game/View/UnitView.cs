using Game.Model;
using UnityEngine;

namespace Game.View
{
    public sealed class UnitView : MonoBehaviour
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private TextMesh hpLabel;

        public int SlotIndex { get; private set; }

    }
}
