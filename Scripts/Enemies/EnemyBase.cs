using Godot;
using System.Collections.Generic;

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
        private bool _isDead = false;
        private ZombieRig _rig;
        private const float Gravity = 20f;

        private const float ReachDistance = 1.2f;
        private const float PushFriction = 28f;
        private const string Group = "enemies";

        private Vector3 _push = Vector3.Zero;
        private float _slowFactor = 1f;
        private float _slowRemaining = 0f;

        public Node3D Target;

        /// <summary>Routes around obstacles towards the target; without it, enemies walk straight.</summary>
        public FlowField Paths;

        public override void _Ready()
        {
            CurrentHealth = MaxHealth;
            AddToGroup(Group);

            SetCollisionLayerValue(1, false); // on by default, but layer 1 is the world: it blocks shots and sight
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

            _rig = new ZombieRig();
            AddChild(_rig);
        }

        /// <summary>Every living enemy within a horizontal distance of a point.</summary>
        public static List<EnemyBase> Within(Node context, Vector3 center, float radius)
        {
            var found = new List<EnemyBase>();
            foreach (var node in context.GetTree().GetNodesInGroup(Group))
            {
                if (node is not EnemyBase enemy || enemy._isDead) continue;
                Vector3 offset = enemy.GlobalPosition - center;
                if (offset.X * offset.X + offset.Z * offset.Z <= radius * radius) found.Add(enemy);
            }
            return found;
        }

        /// <summary>Walk at a fraction of normal speed for a moment. Repeated calls refresh it.</summary>
        public void Slow(float factor, float seconds)
        {
            _slowFactor = factor;
            _slowRemaining = seconds;
        }

        /// <summary>Shove with this velocity, which then dies away.</summary>
        public void Push(Vector3 velocity) => _push = velocity;

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _slowRemaining -= dt;
            _push = _push.MoveToward(Vector3.Zero, PushFriction * dt);
            float speed = _slowRemaining > 0f ? MoveSpeed * _slowFactor : MoveSpeed;
            if (_damageTickRemaining > 0f) _damageTickRemaining -= dt;

            if (Target != null && IsInstanceValid(Target))
            {
                Vector3 toTarget = Target.GlobalPosition - GlobalPosition;
                toTarget.Y = 0;
                if (toTarget.LengthSquared() > 0.01f)
                {
                    Vector3 dir = WalkDirection(toTarget);
                    Velocity = new Vector3(dir.X * speed, Velocity.Y, dir.Z * speed);
                    float facing = Mathf.Atan2(-dir.X, -dir.Z);
                    _rig.Rotation = new Vector3(0, Mathf.LerpAngle(_rig.Rotation.Y, facing, Mathf.Min(1f, dt * 8f)), 0);
                }
                else
                {
                    Velocity = new Vector3(0, Velocity.Y, 0);
                }
            }

            // While being shoved, an enemy can't walk.
            if (_push != Vector3.Zero) Velocity = new Vector3(_push.X, Velocity.Y, _push.Z);

            if (!IsOnFloor())
            {
                Velocity -= new Vector3(0, Gravity * dt, 0);
            }

            MoveAndSlide();
            _rig.Velocity = Velocity;

            for (int i = 0; i < GetSlideCollisionCount(); i++)
            {
                var collision = GetSlideCollision(i);
                if (collision.GetCollider() is PlayerController player && _damageTickRemaining <= 0f)
                {
                    player.ApplyContactDamage(ContactDamage);
                    _rig.PlayAttack();
                    _damageTickRemaining = ContactDamageIntervalSeconds;
                }
            }
        }

        private Vector3 WalkDirection(Vector3 toTarget)
        {
            Vector3 from = GlobalPosition, to = from + toTarget;
            if (Paths != null && toTarget.Length() > ReachDistance && !Paths.HasClearLine(from.X, from.Z, to.X, to.Z))
            {
                var (x, z) = Paths.Direction(from.X, from.Z);
                if (x != 0f || z != 0f) return new Vector3(x, 0, z);
            }
            return toTarget.Normalized();
        }

        public void TakeDamage(float amount)
        {
            if (_isDead) return; // two shots can land in the same frame
            CurrentHealth -= amount;
            _rig.PlayHit();
            Effects.EnemyHit(GetParent<Node3D>(), GlobalPosition + Vector3.Up);
            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            _isDead = true;
            XPManager.Instance?.AddXP(XPReward);

            // Leave the body behind to fall over; the rig frees itself afterwards.
            var arena = GetParent<Node3D>();
            _rig.Reparent(arena);
            _rig.PlayDeath(removeCorpse: true);
            Effects.EnemyDeath(arena, GlobalPosition + Vector3.Up);
            QueueFree();
        }
    }
}
