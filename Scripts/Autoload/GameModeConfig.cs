using Godot;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Holds the currently selected RoundMode and exposes the
    /// derived numbers the rest of the game needs. The actual math lives in
    /// RoundModeMath.cs (a plain C# class with zero Godot dependency, so it can
    /// be unit-tested with plain `dotnet test` -- see Tests/RoundModeMathTests.cs)
    /// -- this class is just the thin Node-based wrapper that plugs into Godot's
    /// autoload/[Export] system.
    ///
    /// Register as an autoload named "GameModeConfig" in project.godot.
    /// </summary>
    public partial class GameModeConfig : Node
    {
        public static GameModeConfig Instance { get; private set; }

        [Export] public RoundMode CurrentMode = RoundMode.Standard;

        public const float UpgradeIntervalSeconds = RoundModeMath.UpgradeIntervalSeconds;

        public override void _EnterTree()
        {
            Instance = this;
        }

        public float RoundLengthSeconds => RoundModeMath.RoundLengthSeconds(CurrentMode);

        public float SpawnRateMultiplier => RoundModeMath.SpawnRateMultiplier(CurrentMode);

        public int UpgradesForInterruption(int interruptionIndex) =>
            RoundModeMath.UpgradesForInterruption(CurrentMode, interruptionIndex);
    }
}
