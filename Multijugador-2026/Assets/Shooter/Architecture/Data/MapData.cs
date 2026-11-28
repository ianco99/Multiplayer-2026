using ianco99.ToolBox.Blueprints;

namespace Shooter.Architecture.Data
{
    public struct MapData
    {
        [BlueprintParameter("Scene Name")] public string sceneName;
        [BlueprintParameter("Display Name")] public string displayName;
    }
}
