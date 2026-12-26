using Godot;

namespace Survivors
{
    /// <summary>A thrown grenade: arcs to where it was lobbed, blinks for a moment, then goes off.</summary>
    public partial class Grenade : Node3D
    {
        private const float RestHeight = 0.2f;

        private static readonly Color Shell = new("4f6b3a"), Band = new("23272c"), Lever = new("c9d2da"), Fuse = new("ff3b2e");

        /// <summary>Set before adding to the scene: the player's damage multiplier, and the throw.</summary>
        public float Power = 1f;
        public Vector3 From, To;

        private Node3D _body, _light;
        private float _age;

        public override void _Ready()
        {
            _body = Part(
                new(new Vector3(0, -0.09f, 0), new(0.2f, 0.2f), new(0.32f, 0.32f), 0.1f, Shell, 0f),
                new(new Vector3(0, 0.02f, 0), new(0.34f, 0.34f), new(0.34f, 0.34f), 0.12f, Shell, 0f),
                new(new Vector3(0, 0.02f, 0), new(0.36f, 0.36f), new(0.36f, 0.36f), 0.04f, Band, 0f),
                new(new Vector3(0, 0.13f, 0), new(0.32f, 0.32f), new(0.18f, 0.18f), 0.1f, Shell, 0f),
                new(new Vector3(0, 0.22f, 0), new(0.12f, 0.12f), new(0.1f, 0.1f), 0.08f, Band, 0f),
                new(new Vector3(0.11f, 0.2f, 0), new(0.14f, 0.06f), new(0.1f, 0.06f), 0.04f, Lever, 0f));
            _light = Part(new LowPoly.Block(new Vector3(0, 0.29f, 0), new(0.09f, 0.09f), new(0.07f, 0.07f), 0.07f, Fuse, 1f));
            _body.AddChild(_light);
            AddChild(_body);
            Scale = Vector3.One * 1.3f;
            GlobalPosition = From;
        }

        public override void _PhysicsProcess(double delta)
        {
            _age += (float)delta;
            float t = Mathf.Min(1f, _age / AbilityData.GrenadeFlightSeconds);
            if (t < 1f)
            {
                GlobalPosition = From.Lerp(To + Vector3.Up * RestHeight, t) + Vector3.Up * (AbilityData.GrenadeArcHeight * 4f * t * (1f - t));
                _body.Rotation = new Vector3(t * Mathf.Tau * 2f, 0, t * Mathf.Tau);
                return;
            }

            GlobalPosition = To + Vector3.Up * RestHeight;
            _body.Rotation = Vector3.Zero;
            _light.Visible = (int)(_age * 16f) % 2 == 0;
            if (_age >= AbilityData.GrenadeFlightSeconds + AbilityData.GrenadeFuseSeconds) Explode();
        }

        private void Explode()
        {
            Effects.Explosion(GetParent<Node3D>(), To, AbilityData.GrenadeRadius);
            foreach (var enemy in EnemyBase.Within(this, To, AbilityData.GrenadeRadius))
            {
                enemy.TakeDamage(AbilityData.GrenadeDamage * Power);
            }
            QueueFree();
        }

        private static MeshInstance3D Part(params LowPoly.Block[] blocks) => new()
        {
            Mesh = LowPoly.Merge(new(blocks)),
            MaterialOverride = LowPoly.BlockMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
    }
}
