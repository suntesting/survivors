using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Every enemy: chases its target, deals contact damage, has HP, and grants
    /// shared party XP on death (GDD sections 3 and 8). Kind picks
    /// its numbers from EnemyData and its model from EnemyRig.Create, and special
    /// moves are in SpecialMove.cs. Built via code, no .tscn -- see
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
        private SpecialMove _special;
        private const float Gravity = 20f;

        private const float ReachDistance = 1.2f;

        /// <summary>Decides the stats and the model. Set before adding to the scene.</summary>
        public EnemyKind Kind = EnemyKind.Walker;
        public StageId Stage = GameModeConfig.Instance.CurrentStage;

        /// <summary>One of the small ones left behind by a Split enemy.</summary>
        public bool IsFragment;

        public EnemyRig Rig { get; private set; }

        private const float MinQuietSeconds = 5f, MaxQuietSeconds = 16f;
        private const float PushFriction = 28f;
        private const float FragmentScale = 0.6f;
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
            if (IsFragment) _stats = EnemyData.FragmentOf(_stats);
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

            Rig ??= EnemyRig.Create(Stage, Kind);
            AddChild(Rig);
            if (IsFragment) Rig.Scale *= FragmentScale;
            _special = SpecialMove.Create(this, _stats);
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
                var (sound, pitch) = EnemyFlavour.Voice(Stage, Kind);
                Sfx.Play(sound, GlobalPosition, IsFragment ? pitch * 1.5f : pitch);
            }
            _push = _push.MoveToward(Vector3.Zero, PushFriction * dt);
            float speed = _slowRemaining > 0f ? MoveSpeed * _slowFactor : MoveSpeed;
            if (_damageTickRemaining > 0f) _damageTickRemaining -= dt;

            if (Target != null && IsInstanceValid(Target))
            {
                Vector3 toTarget = Target.GlobalPosition - GlobalPosition;
                toTarget.Y = 0;
                if (_special != null && _push == Vector3.Zero && _special.Tick(dt, toTarget))
                {
                    Velocity = new Vector3(_special.Velocity.X, Velocity.Y, _special.Velocity.Z);
                    Face(_special.Facing, dt * 14f);
                }
                else if (toTarget.LengthSquared() > 0.01f)
                {
                    Vector3 dir = WalkDirection(toTarget);
                    Velocity = new Vector3(dir.X * speed, Velocity.Y, dir.Z * speed);
                    Face(dir, dt * 8f);
                }
                else
                {
                    Velocity = new Vector3(0, Velocity.Y, 0);
                }
            }

            // While being shoved, an enemy can't walk.
            if (_push != Vector3.Zero)
            {
                _special?.Interrupt();
                Velocity = new Vector3(_push.X, Velocity.Y, _push.Z);
            }

            if (!IsOnFloor())
            {
                Velocity -= new Vector3(0, Gravity * dt, 0);
            }

            MoveAndSlide();
            Rig.Velocity = Velocity;

            // Each lookup makes a new object, so only look when a hit is due, and free it at once. Leaving
            // thousands to the garbage collector can crash the engine as it closes.
            for (int i = 0; _damageTickRemaining <= 0f && i < GetSlideCollisionCount(); i++)
            {
                using var collision = GetSlideCollision(i);
                if (collision.GetCollider() is PlayerController player)
                {
                    player.ApplyContactDamage(_stats.ContactDamage);
                    Rig.PlayAttack();
                    _special?.CutShort();
                    if (Kind == EnemyKind.Brute) Effects.Slam(GetParent<Node3D>(), player.GlobalPosition);
                    _damageTickRemaining = _stats.AttackInterval;
                }
            }
        }

        private void Face(Vector3 direction, float amount)
        {
            float facing = Mathf.Atan2(-direction.X, -direction.Z);
            Rig.Rotation = new Vector3(0, Mathf.LerpAngle(Rig.Rotation.Y, facing, Mathf.Min(1f, amount)), 0);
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
            Rig.PlayHit();
            Effects.EnemyHit(GetParent<Node3D>(), GlobalPosition + Vector3.Up, EnemyFlavour.Blood(Stage, Kind));
            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            _isDead = true;
            Coin.Drop(GetParent<Node3D>(), GlobalPosition, XPReward);
            if (!IsFragment) RoundManager.Instance?.Record.AddKill(Kind); // its halves aren't separate kills

            // Leave the body behind to fall over; the rig frees itself afterwards.
            var arena = GetParent<Node3D>();
            Rig.EndMove();
            Rig.Reparent(arena);
            Rig.PlayDeath(removeCorpse: true);
            var (cry, pitch) = EnemyFlavour.DeathCry(Stage, Kind);
            Effects.EnemyDeath(arena, GlobalPosition + Vector3.Up, EnemyFlavour.Blood(Stage, Kind), EnemyFlavour.Remains(Stage), cry, pitch);
            if (_stats.Move == EnemyMove.Split) Split(arena);
            QueueFree();
        }

        private void Split(Node3D arena)
        {
            // Sideways as seen from the player, so that both halves stay in view.
            Vector3 side = Rig.GlobalBasis.X.Normalized() * 0.5f;
            foreach (Vector3 offset in new[] { side, -side })
            {
                Vector3 at = GlobalPosition + offset;
                if (Paths != null && !Paths.IsFree(at.X, at.Z)) at = GlobalPosition;
                var half = new EnemyBase { Kind = Kind, Stage = Stage, IsFragment = true, Target = Target, Paths = Paths, Position = at };
                if (Rig is SlimeRig whole) half.Rig = new SlimeRig { Jelly = whole.Jelly };
                // Damage arrives in the middle of a physics step, when bodies can't be added.
                arena.CallDeferred(Node.MethodName.AddChild, half);
                half._push = offset * 12f; // they burst apart
            }
        }
    }
}
