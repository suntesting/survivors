using Godot;

namespace Survivors
{
    /// <summary>Lighting and ground visuals shared by the game and the animation lab.</summary>
    public static class Arena
    {
        public static void AddLighting(Node3D parent, StageId stage = StageId.Zombies)
        {
            var look = StageLook.Of(stage);
            parent.AddChild(new DirectionalLight3D
            {
                Rotation = new Vector3(Mathf.DegToRad(-55f), Mathf.DegToRad(-30f), 0),
                LightColor = look.Sun,
                LightEnergy = look.SunEnergy
            });
            parent.AddChild(new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    BackgroundMode = Godot.Environment.BGMode.Color,
                    BackgroundColor = new Color("0d0f17"),
                    AmbientLightSource = Godot.Environment.AmbientSource.Color,
                    AmbientLightColor = look.Ambient,
                    AmbientLightEnergy = look.AmbientEnergy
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
