using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Every enemy: chases its target, deals contact damage, has HP, and grants
    /// shared party XP on death (GDD sections 3 and 8). Kind picks
    /// its numbers from EnemyData and its model from ZombieRig.Create. Built via code, no .tscn -- see
    /// PlayerController.cs for why.
    /// </summary>
    public partial class EnemyBase : CharacterBody3D
    {
        // Filled in from EnemyData when it enters the scene.
        public float MoveSpeed { get; set; }
        public int XPReward { get; private set; }

        private EnemyStats _stats;
        protected float CurrentHealth;
        private float _damageTickRemaining = 0f;
        private bool _isDead = false;
        private ZombieRig _rig;
        private const float Gravity = 20f;

        private const float ReachDistance = 1.2f;

        /// <summary>Decides the stats and the model. Set before adding to the scene.</summary>
        public EnemyKind Kind = EnemyKind.Walker;
        public StageId Stage = GameModeConfig.Instance.CurrentStage;

        private const float MinQuietSeconds = 5f, MaxQuietSeconds = 16f;
        private const float PushFriction = 28f;
        private const string Group = "enemies";

        private float _untilNoise = (float)GD.RandRange(0.5, MaxQuietSeconds);
        private Vector3 _push = Vector3.Zero;
        private float _slowFactor = 1f;
        private float _slowRemaining = 0f;

        public Node3D Target;

        /// <summary>Routes around obstacles towards the target; without it, enemies walk straight.</summary>
        public FlowField Paths;

        public override void _Ready()
        {
            _stats = EnemyData.Of(Stage, Kind);
            CurrentHealth = _stats.MaxHealth;
            MoveSpeed = _stats.MoveSpeed;
            XPReward = _stats.XPReward;
            AddToGroup(Group);

            WallMinSlideAngle = 0f; // always slide along cover; the default sticks when meeting it head-on
            SetCollisionLayerValue(1, false); // on by default, but layer 1 is the world: it blocks shots and sight
            SetCollisionLayerValue(3, true); // enemies live on layer 3
            SetCollisionMaskValue(1, true);  // world/ground
            SetCollisionMaskValue(2, true);  // player
            SetCollisionMaskValue(3, true);  // other enemies (keeps them from fully stacking)

            var collisionShape = new CollisionShape3D
            {
                Shape = new CapsuleShape3D { Radius = _stats.Radius, Height = _stats.Height },
                Position = new Vector3(0, _stats.Height / 2f, 0)
            };
            AddChild(collisionShape);

            _rig = ZombieRig.Create(Stage, Kind);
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

        /// <summary>Shove with this velocity, which then dies away. Heavy enemies feel less of it, unless ignoreWeight.</summary>
        public void Push(Vector3 velocity, bool ignoreWeight = false) =>
            _push = velocity * (ignoreWeight ? Mathf.Max(1f, _stats.PushFactor) : _stats.PushFactor);

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _slowRemaining -= dt;
            _untilNoise -= dt;
            if (_untilNoise <= 0f)
            {
                _untilNoise = (float)GD.RandRange(MinQuietSeconds, MaxQuietSeconds);
                Sfx.Play(Voice(Kind), GlobalPosition);
            }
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
                    player.ApplyContactDamage(_stats.ContactDamage);
                    _rig.PlayAttack();
                    if (Kind == EnemyKind.Brute) Effects.Slam(GetParent<Node3D>(), player.GlobalPosition);
                    _damageTickRemaining = _stats.AttackInterval;
                }
            }
        }

        private static SoundId Voice(EnemyKind kind) => kind switch
        {
            EnemyKind.Runner => SoundId.Screech,
            EnemyKind.Brute => SoundId.Roar,
            _ => SoundId.Groan
        };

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
            Coin.Drop(GetParent<Node3D>(), GlobalPosition, XPReward);
            RoundManager.Instance?.Record.AddKill(Kind);

            // Leave the body behind to fall over; the rig frees itself afterwards.
            var arena = GetParent<Node3D>();
            _rig.Reparent(arena);
            _rig.PlayDeath(removeCorpse: true);
            Effects.EnemyDeath(arena, GlobalPosition + Vector3.Up, Kind switch
            {
                EnemyKind.Runner => 1.35f,
                EnemyKind.Brute => 0.65f,
                _ => 1f
            });
            QueueFree();
        }
    }
}
