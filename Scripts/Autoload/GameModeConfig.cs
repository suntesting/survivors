using Godot;

namespace Survivors
{
    /// <summary>Autoload singleton. The stage and round mode chosen for the next round; the numbers are in RoundModeMath and StageData.</summary>
    public partial class GameModeConfig : Node
    {
        public static GameModeConfig Instance { get; private set; }

        [Export] public RoundMode CurrentMode = RoundMode.Standard;
        [Export] public StageId CurrentStage = StageId.Zombies;

        public override void _EnterTree() => Instance = this;

        public float RoundLengthSeconds => RoundModeMath.RoundLengthSeconds(CurrentMode);

        public float SpawnRateMultiplier => RoundModeMath.SpawnRateMultiplier(CurrentMode);
    }
}
