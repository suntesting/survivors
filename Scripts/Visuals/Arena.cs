using Godot;

namespace Survivors
{
    /// <summary>Lighting and ground visuals shared by the game and the animation lab.</summary>
    public static class Arena
    {
        public static void AddLighting(Node3D parent, StageId stage = StageId.Zombies)
        {
            parent.AddChild(new DirectionalLight3D
            {
                Rotation = new Vector3(Mathf.DegToRad(-55f), Mathf.DegToRad(-30f), 0),
                LightColor = new Color("ffe9c9"),
                LightEnergy = 1.1f
            });
            parent.AddChild(new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    BackgroundMode = Godot.Environment.BGMode.Color,
                    BackgroundColor = new Color("1c2126"),
                    AmbientLightSource = Godot.Environment.AmbientSource.Color,
                    AmbientLightColor = new Color("9fb4cc"),
                    AmbientLightEnergy = 0.55f
                }
            });
        }

        public static void AddGround(Node3D parent, float halfSize)
        {
            parent.AddChild(new MeshInstance3D
            {
                Mesh = LowPoly.Single(Vector2.One * halfSize * 2f, Vector2.One * halfSize * 2f, 0.1f, new Color("4a5242")),
                MaterialOverride = LowPoly.BlockMaterial,
                Position = new Vector3(0, -0.05f, 0)
            });
        }
    }
}
