using Godot;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Drives the round countdown (GDD section 9.1), exposes
    /// ElapsedFraction for the spawner's difficulty ramp, and fires round
    /// win/lose. Round mode (Standard/Fast/Blitz) comes from GameModeConfig.
    ///
    /// Register as an autoload named "RoundManager" in project.godot.
    /// </summary>
    public partial class RoundManager : Node
    {
        public static RoundManager Instance { get; private set; }

        [Signal] public delegate void RoundStartedEventHandler();
        [Signal] public delegate void RoundEndedEventHandler(bool won);
        [Signal] public delegate void TimeRemainingChangedEventHandler(float secondsRemaining);

        public bool IsRoundActive { get; private set; } = false;
        public float ElapsedSeconds { get; private set; } = 0f;
        public float RoundLengthSeconds { get; private set; } = 1200f;

        /// <summary>Kills and upgrades of the current round, or the last one once it has ended.</summary>
        public RoundRecord Record { get; private set; } = new();

        /// <summary>For GDScript tests, which can't see plain C# classes.</summary>
        public int Kills => Record.TotalKills;

        public float ElapsedFraction => RoundLengthSeconds > 0f
            ? Mathf.Clamp(ElapsedSeconds / RoundLengthSeconds, 0f, 1f)
            : 0f;

        private bool _playerDown;

        public override void _EnterTree()
        {
            Instance = this;
        }

        public override void _Process(double delta)
        {
            if (!IsRoundActive || _playerDown) return;

            ElapsedSeconds += (float)delta;
            EmitSignal(SignalName.TimeRemainingChanged, Mathf.Max(0f, RoundLengthSeconds - ElapsedSeconds));

            if (ElapsedSeconds >= RoundLengthSeconds)
            {
                EndRound(won: true);
            }
        }

        public void StartRound()
        {
            RoundLengthSeconds = DebugOptions.RoundSeconds ?? GameModeConfig.Instance.RoundLengthSeconds;
            ElapsedSeconds = 0f;
            Record = new RoundRecord();
            _playerDown = false;
            IsRoundActive = true;
            XPManager.Instance?.ResetForNewRound();
            EmitSignal(SignalName.RoundStarted);
        }

        /// <summary>The player died. Stops the clock, so running it out during the death animation isn't a win.</summary>
        public void PlayerDown() => _playerDown = true;

        /// <summary>Alpha is single-player, so the lone player dying ends the round -- the shape matches "party wiped" for later co-op.</summary>
        public void PlayerWiped()
        {
            EndRound(won: false);
        }

        private void EndRound(bool won)
        {
            if (!IsRoundActive) return;
            IsRoundActive = false;
            if (won) SaveManager.Instance.RecordWin(GameModeConfig.Instance.CurrentStage);
            EmitSignal(SignalName.RoundEnded, won);
        }
    }
}
