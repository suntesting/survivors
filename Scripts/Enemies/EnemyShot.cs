using Godot;

namespace Survivors
{
    /// <summary>
    /// A slow glowing ball fired by an enemy. Flies over low cover and bursts on
    /// walls, tall cover and the player. Not an Area3D: those are the player's shots.
    /// </summary>
    public partial class EnemyShot : Node3D
    {
        private const float LifetimeSeconds = 4f;
        private const float HitDistance = 0.55f; // the player's radius and most of the ball's
        private const uint WorldLayer = 1;

        public Vector3 Direction = Vector3.Forward;
        public float Speed = 6f;
        public float Damage = 10f;
        public Color Color = Colors.White;
        public PlayerController Target;

        private MeshInstance3D _ball;
        private float _age;

        public override void _Ready()
        {
            _ball = new MeshInstance3D
            {
                Mesh = LowPoly.Merge(new()
                {
                    new(new Vector3(0, 0.08f, 0), Vector2.One * 0.36f, Vector2.One * 0.18f, 0.16f, Color, 1f, 8),
                    new(new Vector3(0, -0.08f, 0), Vector2.One * 0.18f, Vector2.One * 0.36f, 0.16f, Color, 1f, 8),
                    new(new Vector3(0, 0.17f, 0), Vector2.One * 0.16f, Vector2.One * 0.12f, 0.03f, Colors.White, 1f, 8)
                }),
                MaterialOverride = LowPoly.BlockMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            AddChild(_ball);
            var glow = LowPoly.SoftDisc(1.3f, new Color(Color, 0.5f));
            glow.Position = new Vector3(0, 0.05f - ArenaLayout.ShotHeight, 0);
            AddChild(glow);
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _age += dt;
            _ball.Scale = Vector3.One * (1f + 0.15f * Mathf.Sin(_age * 25f));

            Vector3 from = GlobalPosition, to = from + Direction * Speed * dt;
            var path = PhysicsRayQueryParameters3D.Create(from, to + Direction * 0.15f, WorldLayer);
            path.HitFromInside = true;
            if (_age > LifetimeSeconds || GetWorld3D().DirectSpaceState.IntersectRay(path).Count > 0)
            {
                Burst();
                return;
            }
            GlobalPosition = to;

            if (!IsInstanceValid(Target) || Target.IsDead) return;
            Vector3 gap = Target.GlobalPosition - to;
            if (gap.X * gap.X + gap.Z * gap.Z > HitDistance * HitDistance) return;
            Target.ApplyContactDamage(Damage); // does nothing in the middle of a dodge
            Burst();
        }

        private void Burst()
        {
            Effects.ShotBurst(GetParent<Node3D>(), GlobalPosition, Color);
            QueueFree();
        }
    }
}
