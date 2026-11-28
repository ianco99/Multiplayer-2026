using ianco99.ToolBox.Blueprints;

namespace Shooter.View.Data
{
    public struct BlockKindData
    {
        [BlueprintParameter("Color R")] public float colorRed;
        [BlueprintParameter("Color G")] public float colorGreen;
        [BlueprintParameter("Color B")] public float colorBlue;
        [BlueprintParameter("Is Visible")] public bool isVisible;
        [BlueprintParameter("Has Collider")] public bool hasCollider;
    }
}
