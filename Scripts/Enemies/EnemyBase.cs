using Godot;

namespace Survivors
{
    /// <summary>
    /// Base enemy: chases its target, deals contact damage, has HP, and grants
    /// shared party XP on death (GDD sections 3 and 8). Alpha ships one concrete
    /// enemy (ZombieBasic); more enemy types plug in later by subclassing this
    /// and/or tuning the exported stats. Built via code, no .tscn -- see
    /// PlayerController.cs for why.
    /// </summary>
    public partial class EnemyBase : CharacterBody3D
    {
        [Export] public float MaxHealth = 30f;
        [Export] public float MoveSpeed = 3.2f;
        [Export] public float ContactDamage = 10f;
        [Export] public float ContactDamageIntervalSeconds = 1.0f;
        [Export] public int XPReward = 5;

        protected float CurrentHealth;
        private float _damageTickRemaining = 0f;
        private const float Gravity = 20f;

        public Node3D Target;

        public override void _Ready()
        {
            CurrentHealth = MaxHealth;

            SetCollisionLayerValue(3, true); // enemies live on layer 3
            SetCollisionMaskValue(1, true);  // world/ground
            SetCollisionMaskValue(2, true);  // player
            SetCollisionMaskValue(3, true);  // other enemies (keeps them from fully stacking)

            var collisionShape = new CollisionShape3D
            {
                Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.6f },
                Position = new Vector3(0, 0.8f, 0)
            };
            AddChild(collisionShape);

            var mesh = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.4f, Height = 1.6f },
                Position = new Vector3(0, 0.8f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.1f, 0.1f) }
            };
            AddChild(mesh);
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            if (_damageTickRemaining > 0f) _damageTickRemaining -= dt;

            if (Target != null && IsInstanceValid(Target))
            {
                Vector3 toTarget = Target.GlobalPosition - GlobalPosition;
                toTarget.Y = 0;
                if (toTarget.LengthSquared() > 0.01f)
                {
                    Vector3 dir = toTarget.Normalized();
                    Velocity = new Vector3(dir.X * MoveSpeed, Velocity.Y, dir.Z * MoveSpeed);
                }
                else
                {
                    Velocity = new Vector3(0, Velocity.Y, 0);
                }
            }

            if (!IsOnFloor())
            {
                Velocity -= new Vector3(0, Gravity * dt, 0);
            }

            MoveAndSlide();

            for (int i = 0; i < GetSlideCollisionCount(); i++)
            {
                var collision = GetSlideCollision(i);
                if (collision.GetCollider() is PlayerController player && _damageTickRemaining <= 0f)
                {
                    player.ApplyContactDamage(ContactDamage);
                    _damageTickRemaining = ContactDamageIntervalSeconds;
                }
            }
        }

        public void TakeDamage(float amount)
        {
            CurrentHealth -= amount;
            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            XPManager.Instance?.AddXP(XPReward);
            QueueFree();
        }
    }
}
