using Godot;

namespace Survivors
{
    /// <summary>Money dropped by an enemy. Walking over it pays XP.</summary>
    public partial class Coin : Node3D
    {
        /// <summary>Drops this much value at a point. Must be called while both are in the scene.</summary>
        public static void Drop(Node3D arena, Vector3 position, int value) => XPManager.Instance.Collect(value);
    }
}
