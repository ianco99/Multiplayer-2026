using ianco99.ToolBox.Blueprints;

namespace Shooter.Architecture.Data
{
    public struct WeaponData
    {
        [BlueprintParameter("Index")] public int index;
        [BlueprintParameter("Display Name")] public string displayName;
        [BlueprintParameter("Magazine")] public int magazine;
        [BlueprintParameter("Cadence")] public float cadence;
        [BlueprintParameter("Damage")] public int damage;
        [BlueprintParameter("Range")] public float range;
    }
}
