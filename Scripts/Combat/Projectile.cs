using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Simple straight-line projectile, built entirely via code (see
    /// PlayerController.cs for why the alpha avoids hand-authored .tscn files).
    /// Moves forward each physics frame and damages the first EnemyBase it
    /// touches (and the next ones, if it pierces), then frees itself. Lifetime-capped so stray shots don't leak.
    /// </summary>
    public partial class Projectile : Area3D
    {
        public Vector3 Direction = Vector3.Forward;
        public float Speed = 18f;
        public float Damage = 10f;
        public float LifetimeSeconds = 2.5f;

        /// <summary>The shooter's damage multiplier: stronger shots look bigger and hotter.</summary>
        public float Power = 1f;

        /// <summary>How many enemies the shot goes through before the one it stops in.</summary>
        public int Pierce = 0;

        private readonly HashSet<ulong> _hit = new();
        private float _age = 0f;

        public override void _Ready()
        {
            CollisionLayer = 0;
            SetCollisionMaskValue(1, true); // world
            SetCollisionMaskValue(3, true); // layer 3 = enemies (see EnemyBase)
            Monitoring = true;

            var shape = new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.12f } };
            AddChild(shape);

            var mesh = new MeshInstance3D
            {
                Mesh = LowPoly.Single(new Vector2(0.09f, 0.55f), new Vector2(0.06f, 0.45f), 0.09f, PowerColor(), 0.8f),
                MaterialOverride = LowPoly.BlockMaterial,
                Scale = Vector3.One * Mathf.Clamp(0.7f + 0.3f * Power, 1f, 2f)
            };
            Rotation = new Vector3(0, Mathf.Atan2(-Direction.X, -Direction.Z), 0);
            AddChild(mesh);

            BodyEntered += OnBodyEntered;
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _age += dt;
            GlobalPosition += Direction * Speed * dt;
            if (_age >= LifetimeSeconds)
            {
                QueueFree();
            }
        }

        // Stepped, so shots of similar power share one cached mesh.
        private Color PowerColor() => Power switch
        {
            < 1.25f => new Color("ffd83a"),
            < 1.75f => new Color("ff9a2e"),
            _ => new Color("ff4f2e")
        };

        private void OnBodyEntered(Node3D body)
        {
            // Two bodies can be reported in one frame, after the shot is already spent.
            if (IsQueuedForDeletion() || !_hit.Add(body.GetInstanceId())) return;

            // Anything else it can touch is part of the arena: walls and tall cover.
            Effects.BulletHit(GetParent<Node3D>(), GlobalPosition);
            if (body is EnemyBase enemy)
            {
                enemy.TakeDamage(Damage);
                if (Pierce-- > 0) return;
            }
            QueueFree();
        }
    }
}
