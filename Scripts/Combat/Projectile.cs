using Godot;

namespace Survivors
{
    /// <summary>
    /// Simple straight-line projectile, built entirely via code (see
    /// PlayerController.cs for why the alpha avoids hand-authored .tscn files).
    /// Moves forward each physics frame and damages the first EnemyBase it
    /// touches, then frees itself. Lifetime-capped so stray shots don't leak.
    /// </summary>
    public partial class Projectile : Area3D
    {
        public Vector3 Direction = Vector3.Forward;
        public float Speed = 18f;
        public float Damage = 10f;
        public float LifetimeSeconds = 2.5f;

        private float _age = 0f;

        public override void _Ready()
        {
            CollisionLayer = 0;
            SetCollisionMaskValue(3, true); // layer 3 = enemies (see EnemyBase)
            Monitoring = true;

            var shape = new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.12f } };
            AddChild(shape);

            var mesh = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.85f, 0.2f) }
            };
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

        private void OnBodyEntered(Node3D body)
        {
            if (body is EnemyBase enemy)
            {
                enemy.TakeDamage(Damage);
                QueueFree();
            }
        }
    }
}
