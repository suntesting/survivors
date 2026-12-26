using Godot;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. What the coins picked up in a round are worth: XP towards
    /// the next level, and prize money for the scoreboard. Alpha has one local
    /// player; in co-op each player gets their own LevelProgress.
    /// </summary>
    public partial class XPManager : Node
    {
        /// <summary>Prize money per point of coin value. Only for show.</summary>
        public const int CashPerCoinValue = 100;

        public static XPManager Instance { get; private set; }

        /// <summary>The bar moved. Read Progress and Cash for the new values.</summary>
        [Signal] public delegate void XPChangedEventHandler();
        /// <summary>The bar filled up, this many times over.</summary>
        [Signal] public delegate void LeveledUpEventHandler(int levels);

        public LevelProgress Progress { get; private set; } = new();
        public int Cash { get; private set; }

        // For GDScript tests, which can't see plain C# classes.
        public int Level => Progress.Level;
        public int CurrentXP => Progress.XP;

        private float _fraction; // left over from the XP bonus, so small coins aren't rounded away

        public override void _EnterTree() => Instance = this;

        public void ResetForNewRound()
        {
            Progress = new LevelProgress();
            Cash = 0;
            _fraction = 0f;
            EmitSignal(SignalName.XPChanged);
        }

        /// <summary>The player picked up a coin.</summary>
        public void Collect(int value)
        {
            if (!RoundManager.Instance.IsRoundActive) return;
            Cash += value * CashPerCoinValue;
            _fraction += value * SaveManager.Instance.XPGainMultiplier;
            int xp = Mathf.FloorToInt(_fraction + 0.001f);
            _fraction -= xp;
            int levels = Progress.Add(xp);
            EmitSignal(SignalName.XPChanged);
            if (levels > 0) EmitSignal(SignalName.LeveledUp, levels);
        }
    }
}
