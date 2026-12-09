using ianco99.ToolBox.Blueprints;

namespace Shooter.View.Data
{
    public struct WeaponViewData
    {
        [BlueprintParameter("Index")] public int index;
        [BlueprintParameter("Tracer Width")] public float tracerWidth;
        [BlueprintParameter("Tracer Seconds")] public float tracerSeconds;
        [BlueprintParameter("Color R")] public float colorRed;
        [BlueprintParameter("Color G")] public float colorGreen;
        [BlueprintParameter("Color B")] public float colorBlue;
    }
}
