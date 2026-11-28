using ianco99.ToolBox.Blueprints;

namespace Shooter.Architecture.Data
{
    public struct PlayerData
    {
        [BlueprintParameter("Health")] public int health;
        [BlueprintParameter("Move Speed")] public float moveSpeed;
        [BlueprintParameter("Jump Speed")] public float jumpSpeed;
        [BlueprintParameter("Gravity")] public float gravity;
        [BlueprintParameter("Eye Height")] public float eyeHeight;
        [BlueprintParameter("Capsule Radius")] public float capsuleRadius;
        [BlueprintParameter("Capsule Height")] public float capsuleHeight;
        [BlueprintParameter("Step Offset")] public float stepOffset;
        [BlueprintParameter("Look Sensitivity")] public float lookSensitivity;
        [BlueprintParameter("Max Pitch")] public float maxPitch;
        [BlueprintParameter("Interpolation Speed")] public float interpolationSpeed;
    }
}
