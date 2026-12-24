using Godot;

namespace Survivors
{
    /// <summary>
    /// Ramps enemy spawn frequency over the round duration (GDD section 8) and
    /// compresses that same schedule for Fast/Blitz via GameModeConfig's
    /// spawn-rate multiplier (GDD section 9.1), so every mode spawns the same
    /// total enemy count by round end -- just faster in the shorter modes.
    ///
    /// Alpha placeholder numbers only; the real difficulty curve and player-count
    /// scaling (GDD sections 8/14, flagged as needing playtesting) come later.
    /// </summary>
    public partial class EnemySpawner : Node3D
    {
        [Export] public float BaselineStartIntervalSeconds = 2.5f;
        [Export] public float BaselineEndIntervalSeconds = 0.6f;
        [Export] public float SpawnRadius = 16f;

        public Node3D Target;
        private const float MinSpawnDistance = 9f;
        private const float PathRefreshSeconds = 0.15f;

        private readonly FlowField _paths = ArenaLayout.BuildFlowField();
        private readonly FlowField _widePaths = ArenaLayout.BuildFlowField(ArenaLayout.WideWalkMargin);
        private float _timeUntilNextSpawn;
        private float _timeUntilPathRefresh;

        public override void _Ready()
        {
            _timeUntilNextSpawn = CurrentBaselineInterval();
        }

        public override void _Process(double delta)
        {
            var round = RoundManager.Instance;
            if (round == null || !round.IsRoundActive) return;

            _timeUntilNextSpawn -= (float)delta;
            if (_timeUntilNextSpawn <= 0f)
            {
                SpawnOne();
                _timeUntilNextSpawn = CurrentBaselineInterval() / GameModeConfig.Instance.SpawnRateMultiplier;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            _timeUntilPathRefresh -= (float)delta;
            if (_timeUntilPathRefresh > 0f || !IsInstanceValid(Target)) return;
            _timeUntilPathRefresh = PathRefreshSeconds;
            _paths.SetTarget(Target.GlobalPosition.X, Target.GlobalPosition.Z);
            _widePaths.SetTarget(Target.GlobalPosition.X, Target.GlobalPosition.Z);
        }

        private float CurrentBaselineInterval()
        {
            var round = RoundManager.Instance;
            float roundFraction = round != null ? round.ElapsedFraction : 0f;
            return Mathf.Lerp(BaselineStartIntervalSeconds, BaselineEndIntervalSeconds, roundFraction);
        }

        private void SpawnOne() => Spawn(EnemyData.Pick(RoundManager.Instance.ElapsedFraction, GD.Randf()));

        private void Spawn(EnemyKind kind)
        {
            if (Target == null) return;
            FlowField paths = kind == EnemyKind.Brute ? _widePaths : _paths;

            GetParent().AddChild(new EnemyBase { Kind = kind, Target = Target, Paths = paths, Position = PickSpawnPoint(paths) });
        }

        /// <summary>An open spot at SpawnRadius from the player, or failing that anywhere open that isn't too close.</summary>
        private Vector3 PickSpawnPoint(FlowField paths)
        {
            Vector3 player = Target.GlobalPosition;
            for (int i = 0; i < 20; i++)
            {
                float angle = GD.Randf() * Mathf.Tau;
                float x = player.X + Mathf.Cos(angle) * SpawnRadius, z = player.Z + Mathf.Sin(angle) * SpawnRadius;
                if (paths.IsFree(x, z)) return new Vector3(x, 0, z);
            }
            while (true)
            {
                float x = (float)GD.RandRange(-ArenaLayout.HalfSize, ArenaLayout.HalfSize);
                float z = (float)GD.RandRange(-ArenaLayout.HalfSize, ArenaLayout.HalfSize);
                bool farEnough = new Vector2(x - player.X, z - player.Z).Length() >= MinSpawnDistance;
                if (farEnough && paths.IsFree(x, z)) return new Vector3(x, 0, z);
            }
        }
    }
}
