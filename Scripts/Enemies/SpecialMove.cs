using Godot;

namespace Survivors
{
    /// <summary>
    /// An enemy's special move. Each one stands still for a visible wind-up, acts,
    /// then pauses for a moment, so that a player who is watching can always get away.
    /// The enemy calls Tick every physics frame and follows Velocity and Facing while it returns true.
    /// </summary>
    public abstract class SpecialMove
    {
        private enum Phase { Waiting, WindUp, Acting, Recovering }

        private const float RetrySeconds = 0.3f, InterruptedSeconds = 1.5f;

        protected readonly EnemyBase Owner;
        protected readonly EnemyStats Stats;
        private Phase _phase = Phase.Waiting;
        private float _remaining;

        /// <summary>Across the ground, in metres a second.</summary>
        public Vector3 Velocity { get; protected set; }
        public Vector3 Facing { get; protected set; }

        protected abstract float WindUpSeconds { get; }
        protected virtual float ActSeconds => 0f;
        protected virtual float RecoverSeconds => 0.35f;

        protected SpecialMove(EnemyBase owner, EnemyStats stats)
        {
            Owner = owner;
            Stats = stats;
            _remaining = stats.MoveCooldown * (float)GD.RandRange(0.1, 0.5);
        }

        public static SpecialMove Create(EnemyBase owner, EnemyStats stats) => stats.Move switch
        {
            EnemyMove.Leap => new LeapMove(owner, stats),
            EnemyMove.Shoot => new ShootMove(owner, stats),
            EnemyMove.Blink => new BlinkMove(owner, stats),
            _ => null // Split happens at death, in EnemyBase
        };

        /// <summary>Checks that the move makes sense from here, and if so starts the wind-up.</summary>
        protected abstract bool TryBegin(Vector3 toTarget);

        /// <summary>The end of the wind-up. Returns false to call it off.</summary>
        protected abstract bool Act(Vector3 toTarget);

        protected virtual void Finish() { }

        /// <summary>True while the move has control of the enemy.</summary>
        public bool Tick(float dt, Vector3 toTarget)
        {
            _remaining -= dt;
            if (_phase == Phase.WindUp && _remaining <= 0f)
            {
                if (Act(toTarget)) Enter(Phase.Acting, ActSeconds);
                else Interrupt();
            }
            if (_phase == Phase.Acting && _remaining <= 0f)
            {
                End();
                Enter(Phase.Recovering, RecoverSeconds);
            }
            if (_phase == Phase.Recovering && _remaining <= 0f)
            {
                Enter(Phase.Waiting, Stats.MoveCooldown * (float)GD.RandRange(0.8, 1.2));
            }
            if (_phase == Phase.Waiting && _remaining <= 0f)
            {
                if (Owner.Target is PlayerController { IsDead: false } && TryBegin(toTarget)) Enter(Phase.WindUp, WindUpSeconds);
                else _remaining = RetrySeconds;
            }
            return _phase != Phase.Waiting;
        }

        /// <summary>Stops a leap that has hit something. Does nothing in the other phases.</summary>
        public void CutShort()
        {
            if (_phase == Phase.Acting) _remaining = 0f;
        }

        /// <summary>Being shoved breaks off the move.</summary>
        public void Interrupt()
        {
            if (_phase is Phase.WindUp or Phase.Acting) End();
            if (_phase != Phase.Waiting) Enter(Phase.Waiting, InterruptedSeconds);
        }

        private void End()
        {
            Velocity = Vector3.Zero;
            Finish();
            Owner.Rig.EndMove();
        }

        private void Enter(Phase phase, float seconds)
        {
            _phase = phase;
            _remaining = seconds;
        }

        protected Node3D Arena => Owner.GetParent<Node3D>();
        protected Color Warning => EnemyFlavour.Warning(Owner.Stage);
    }

    /// <summary>Crouches, then pounces on the spot where the player stood. The landing spot is marked.</summary>
    public sealed class LeapMove : SpecialMove
    {
        private const float MinRange = 3f, MaxRange = 8f;
        private Vector3 _landing;

        protected override float WindUpSeconds => 0.65f;
        protected override float ActSeconds => 0.5f;

        public LeapMove(EnemyBase owner, EnemyStats stats) : base(owner, stats) { }

        protected override bool TryBegin(Vector3 toTarget)
        {
            float distance = toTarget.Length();
            Vector3 from = Owner.GlobalPosition;
            _landing = from + toTarget;
            if (distance < MinRange || distance > MaxRange || !Owner.Paths.HasClearLine(from.X, from.Z, _landing.X, _landing.Z)) return false;

            Facing = toTarget / distance;
            Owner.Rig.PlayTell(WindUpSeconds);
            Effects.Marker(Arena, _landing, 2.2f, Warning, WindUpSeconds + ActSeconds);
            Effects.Warn(Arena, from, Warning, WindUpSeconds);
            Sfx.Play(SoundId.Dodge, from, 0.6f);
            return true;
        }

        protected override bool Act(Vector3 toTarget)
        {
            Vector3 way = _landing - Owner.GlobalPosition;
            way.Y = 0f;
            Velocity = way / ActSeconds;
            Owner.SetCollisionMaskValue(3, false); // over the heads of the others
            Owner.Rig.PlayLeap(ActSeconds);
            return true;
        }

        protected override void Finish() => Owner.SetCollisionMaskValue(3, true);
    }

    /// <summary>Stops to charge up, then fires slow shots that stop at walls and tall cover.</summary>
    public sealed class ShootMove : SpecialMove
    {
        private const float MinRange = 2.5f, MaxRange = 11f;
        private const uint WorldLayer = 1;

        protected override float WindUpSeconds => 0.8f;

        public ShootMove(EnemyBase owner, EnemyStats stats) : base(owner, stats) { }

        protected override bool TryBegin(Vector3 toTarget)
        {
            if (toTarget.Length() is < MinRange or > MaxRange) return false;
            Vector3 muzzle = Owner.GlobalPosition with { Y = ArenaLayout.ShotHeight };
            var sight = PhysicsRayQueryParameters3D.Create(muzzle, muzzle + toTarget, WorldLayer);
            if (Owner.GetWorld3D().DirectSpaceState.IntersectRay(sight).Count > 0) return false;

            Facing = toTarget.Normalized();
            Owner.Rig.PlayTell(WindUpSeconds);
            Effects.Warn(Arena, Owner.GlobalPosition, Warning, WindUpSeconds);
            return true;
        }

        protected override bool Act(Vector3 toTarget)
        {
            Facing = toTarget.Normalized();
            // Spread evenly; a full circle must not put two shots on top of each other.
            bool circle = Stats.ShotSpread >= 360f;
            float step = Stats.Shots <= 1 ? 0f : Stats.ShotSpread / (circle ? Stats.Shots : Stats.Shots - 1);
            for (int i = 0; i < Stats.Shots; i++)
            {
                float angle = Mathf.DegToRad((i - (circle ? 0f : (Stats.Shots - 1) / 2f)) * step);
                Arena.AddChild(new EnemyShot
                {
                    Direction = Facing.Rotated(Vector3.Up, angle),
                    Speed = Stats.ShotSpeed,
                    Damage = Stats.ShotDamage,
                    Color = Warning,
                    Target = (PlayerController)Owner.Target,
                    Position = Owner.GlobalPosition with { Y = ArenaLayout.ShotHeight }
                });
            }
            Sfx.Play(SoundId.Zap, Owner.GlobalPosition, Stats.Shots > 1 ? 0.75f : 1.1f);
            return true;
        }
    }

    /// <summary>Fades away and reappears near the player, at a spot marked in advance.</summary>
    public sealed class BlinkMove : SpecialMove
    {
        private const float MinRange = 4f, MaxRange = 13f, ArriveDistance = 3.4f, TooClose = 2f;
        private Vector3 _spot;

        protected override float WindUpSeconds => 0.8f;
        protected override float RecoverSeconds => 0.5f;

        public BlinkMove(EnemyBase owner, EnemyStats stats) : base(owner, stats) { }

        protected override bool TryBegin(Vector3 toTarget)
        {
            if (toTarget.Length() is < MinRange or > MaxRange) return false;
            Vector3 player = Owner.GlobalPosition + toTarget;
            for (int i = 0; i < 12; i++)
            {
                _spot = player + Vector3.Forward.Rotated(Vector3.Up, GD.Randf() * Mathf.Tau) * ArriveDistance;
                if (!Owner.Paths.IsFree(_spot.X, _spot.Z)) continue;
                Facing = toTarget.Normalized();
                Owner.Rig.PlayTell(WindUpSeconds, vanish: true);
                Effects.Marker(Arena, _spot, 2.4f, Warning, WindUpSeconds);
                Effects.Warn(Arena, Owner.GlobalPosition, Warning, WindUpSeconds);
                return true;
            }
            return false;
        }

        protected override bool Act(Vector3 toTarget)
        {
            Vector3 player = Owner.GlobalPosition + toTarget;
            // Never on top of someone who has walked onto the spot.
            if ((player - _spot).Length() < TooClose) return false;
            Effects.Puff(Arena, Owner.GlobalPosition, Warning);
            Owner.GlobalPosition = _spot;
            Facing = (player - _spot).Normalized();
            Effects.Puff(Arena, _spot, Warning);
            Sfx.Play(SoundId.Blink, _spot);
            return true;
        }
    }
}
