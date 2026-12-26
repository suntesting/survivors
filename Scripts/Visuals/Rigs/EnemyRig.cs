using Godot;

namespace Survivors
{
    /// <summary>
    /// What every enemy model can do: attack, wind up for a special move, leap, and
    /// vanish and reappear. Each stage's models are in their own file next to this one.
    /// </summary>
    public abstract partial class EnemyRig : CharacterRig
    {
        private const float LeapHeight = 1.3f, AppearSeconds = 0.25f;

        protected virtual float SizeFactor => 1f;
        protected virtual float AttackSeconds => 0.5f;

        /// <summary>0 to 1 through an attack, or 0 when not attacking.</summary>
        protected float Attack { get; private set; }

        /// <summary>Rises from 0 to 1 while winding up for a special move.</summary>
        protected float Tell { get; private set; }

        /// <summary>0 on the ground, 1 at the top of a leap.</summary>
        protected float Air { get; private set; }

        /// <summary>1 at the moment an attack lands, fading in and out around it.</summary>
        protected float Strike => Mathf.Sin(Mathf.Pi * Mathf.Clamp(Attack * 1.4f, 0f, 1f));

        private float _attackTime = -1f, _tellTime = -1f, _tellSeconds, _leapTime = -1f, _leapSeconds;
        private float _presence = 1f, _presenceTarget = 1f, _presenceSpeed;

        public static EnemyRig Create(StageId stage, EnemyKind kind) => (stage, kind) switch
        {
            (StageId.Nightfall, EnemyKind.Walker) => new VampireRig(),
            (StageId.Nightfall, EnemyKind.Runner) => new WerewolfRig(),
            (StageId.Nightfall, _) => new ElderVampireRig(),
            (StageId.Robots, EnemyKind.Walker) => new ScrapbotRig(),
            (StageId.Robots, EnemyKind.Runner) => new BuzzsawRig(),
            (StageId.Robots, _) => new LoaderRig(),
            (StageId.Fantasy, EnemyKind.Walker) => new SlimeRig(),
            (StageId.Fantasy, EnemyKind.Runner) => new GryphonRig(),
            (StageId.Fantasy, _) => new TrollRig(),
            (StageId.Aliens, EnemyKind.Walker) => new LittleGreenManRig(),
            (StageId.Aliens, EnemyKind.Runner) => new SaucerRig(),
            (StageId.Aliens, _) => new TripodRig(),
            (StageId.Cosmic, EnemyKind.Walker) => new FishManRig(),
            (StageId.Cosmic, EnemyKind.Runner) => new EelRig(),
            (StageId.Cosmic, _) => new TentacleHorrorRig(),
            (_, EnemyKind.Runner) => new RunnerRig(),
            (_, EnemyKind.Brute) => new BruteRig(),
            _ => new ZombieRig()
        };

        public void PlayAttack() => _attackTime = 0f;

        /// <summary>Winds up for this long. With vanish, the body shrinks away by the end of it.</summary>
        public void PlayTell(float seconds, bool vanish = false)
        {
            _tellTime = 0f;
            _tellSeconds = seconds;
            if (!vanish) return;
            _presenceTarget = 0f;
            _presenceSpeed = 1f / seconds;
        }

        public void PlayLeap(float seconds)
        {
            _tellTime = -1f;
            _leapTime = 0f;
            _leapSeconds = seconds;
        }

        /// <summary>Drops whatever special move was going on, and comes back if vanished.</summary>
        public void EndMove()
        {
            _tellTime = _leapTime = -1f;
            _presenceTarget = 1f;
            _presenceSpeed = 1f / AppearSeconds;
        }

        public override void ResetPose()
        {
            base.ResetPose();
            EndMove();
            _attackTime = -1f;
        }

        protected override void Build()
        {
            UpdateInterval = 1f / 30f;
            Scale = Vector3.One * SizeFactor * (float)GD.RandRange(0.92, 1.08);
            Clock = GD.Randf() * 10f;
            Phase = GD.Randf() * Mathf.Tau;
            BuildBody();
        }

        protected abstract void BuildBody();

        /// <summary>Sets the torso, head and any other joints. The torso's rotation must be set every time.</summary>
        protected abstract void PoseBody(float dt);

        protected sealed override void PoseUpperBody(float dt)
        {
            Attack = Advance(ref _attackTime, AttackSeconds, dt);
            if (_tellTime >= 0f) _tellTime += dt;
            Tell = _tellTime < 0f ? Mathf.MoveToward(Tell, 0f, dt * 8f) : Mathf.Min(_tellTime / _tellSeconds, 1f);
            Air = Mathf.Sin(Mathf.Pi * Advance(ref _leapTime, _leapSeconds, dt));
            _presence = Mathf.MoveToward(_presence, _presenceTarget, dt * _presenceSpeed);

            PoseBody(dt);
            if (IsDying) // the fall takes over
            {
                Whole.Scale = Vector3.One; // it may have been half vanished
                return;
            }
            // Crouch for the wind-up, stretch in the air.
            float tall = 1f - 0.22f * Tell + 0.12f * Air, wide = 1f + 0.12f * Tell - 0.06f * Air;
            float presence = Mathf.Max(0.02f, _presence);
            Whole.Scale = new Vector3(wide * presence, tall * presence, wide * presence);
            Whole.Position = new Vector3(0, Air * LeapHeight / Scale.Y, 0);
        }

        /// <summary>A pair of the same part, mirrored left and right of a joint's centre.</summary>
        protected void Pair(Node3D joint, Vector3 position, Vector2 bottom, Vector2 top, float height, Color color,
            float glow = 0f, int sides = 4, Vector3 tilt = default)
        {
            Part(joint, position, bottom, top, height, color, glow, sides, tilt);
            Part(joint, new Vector3(-position.X, position.Y, position.Z), bottom, top, height, color, glow, sides,
                new Vector3(tilt.X, -tilt.Y, -tilt.Z));
        }

        // Runs a one-shot timer. Returns how far through it is (0 to 1), or 0 when it isn't running.
        private static float Advance(ref float time, float seconds, float dt)
        {
            if (time < 0f) return 0f;
            time += dt;
            if (time < seconds) return time / seconds;
            time = -1f;
            return 0f;
        }
    }
}
