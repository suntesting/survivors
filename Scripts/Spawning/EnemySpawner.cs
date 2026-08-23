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
        private float _timeUntilNextSpawn;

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

        private float CurrentBaselineInterval()
        {
            var round = RoundManager.Instance;
            float roundFraction = round != null ? round.ElapsedFraction : 0f;
            return Mathf.Lerp(BaselineStartIntervalSeconds, BaselineEndIntervalSeconds, roundFraction);
        }

        private void SpawnOne()
        {
            if (Target == null) return;

            var enemy = new ZombieBasic { Target = Target };
            float angle = GD.Randf() * Mathf.Tau;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * SpawnRadius;
            enemy.Position = Target.GlobalPosition + offset;
            GetParent().AddChild(enemy);
        }
    }
}
