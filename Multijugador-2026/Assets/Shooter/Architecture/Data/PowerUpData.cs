using ianco99.ToolBox.Blueprints;

namespace Shooter.Architecture.Data
{
    public struct PowerUpData
    {
        [BlueprintParameter("Speed Multiplier")] public float speedMultiplier;
        [BlueprintParameter("Jump Multiplier")] public float jumpMultiplier;
        [BlueprintParameter("Duration")] public float duration;
        [BlueprintParameter("Respawn Min")] public float respawnMinSeconds;
        [BlueprintParameter("Respawn Max")] public float respawnMaxSeconds;
        [BlueprintParameter("Pickup Radius")] public float pickupRadius;
        [BlueprintParameter("Pickup Retry")] public float pickupRetrySeconds;
        [BlueprintParameter("Spawn Attempts")] public int spawnAttempts;
        [BlueprintParameter("Hover Height")] public float hoverHeight;
    }
}
