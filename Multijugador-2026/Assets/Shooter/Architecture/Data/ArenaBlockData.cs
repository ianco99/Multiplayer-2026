using ianco99.ToolBox.Blueprints;

namespace Shooter.Architecture.Data
{
    public struct ArenaBlockData
    {
        public const string SPAWN_KIND = "Spawn";
        public const string FLOOR_KIND = "Floor";

        [BlueprintParameter("Map")] public string mapID;
        [BlueprintParameter("Kind")] public string kind;
        [BlueprintParameter("Position X")] public float positionX;
        [BlueprintParameter("Position Y")] public float positionY;
        [BlueprintParameter("Position Z")] public float positionZ;
        [BlueprintParameter("Size X")] public float sizeX;
        [BlueprintParameter("Size Y")] public float sizeY;
        [BlueprintParameter("Size Z")] public float sizeZ;
        [BlueprintParameter("Yaw")] public float yaw;

        public bool IsSpawn => kind == SPAWN_KIND;
        public bool IsFloor => kind == FLOOR_KIND;
    }
}
