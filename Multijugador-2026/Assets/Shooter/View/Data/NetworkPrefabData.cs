using ianco99.ToolBox.Blueprints;

namespace Shooter.View.Data
{
    public struct NetworkPrefabData
    {
        [BlueprintParameter("Type ID")] public int typeID;
        [BlueprintParameter("Prefab Resource Path")] public string prefabResourcePath;
    }
}
