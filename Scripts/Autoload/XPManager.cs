using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Holds ONE shared, party-wide XP total for the round
    /// (GDD sections 3 and 10 -- XP is pooled across the squad, not per-player).
    ///
    /// Persistence (GDD section 7): every XP gain is scaled by SaveManager's
    /// "scholar" skill bonus as it's added, and the round's final total is handed
    /// to SaveManager at round end to convert into banked skill points.
    ///
    /// Register as an autoload named "XPManager" in project.godot.
    /// </summary>
    public partial class XPManager : Node
    {
        public static XPManager Instance { get; private set; }

        [Signal] public delegate void XPChangedEventHandler(int newTotal);
        [Signal] public delegate void RoundXPAwardedEventHandler(int totalAwarded, int playerCount);

        public int SharedRoundXP { get; private set; } = 0;

        // Alpha is single-player; this list exists so the "credit every
        // participating player" step already has the right shape for co-op later.
        private readonly List<string> _participatingPlayerIds = new() { "local_player" };

        public override void _EnterTree()
        {
            Instance = this;
        }

        public void ResetForNewRound()
        {
            SharedRoundXP = 0;
            EmitSignal(SignalName.XPChanged, SharedRoundXP);
        }

        /// <summary>Call this whenever any enemy dies, regardless of which player landed the kill.</summary>
        public void AddXP(int amount)
        {
            float multiplier = SaveManager.Instance?.XPGainMultiplier ?? 1f;
            int scaledAmount = Mathf.RoundToInt(amount * multiplier);
            SharedRoundXP += scaledAmount;
            EmitSignal(SignalName.XPChanged, SharedRoundXP);
        }

        /// <summary>
        /// GDD section 3, step 5 / section 7: at round end the full shared total is
        /// credited to every participating player and converted into banked skill
        /// points via SaveManager.
        /// </summary>
        public void AwardRoundEndXP()
        {
            GD.Print($"[XPManager] Round ended. Crediting {SharedRoundXP} XP to {_participatingPlayerIds.Count} player(s): " +
                      string.Join(", ", _participatingPlayerIds));
            SaveManager.Instance?.AwardSkillPointsFromXP(SharedRoundXP);
            EmitSignal(SignalName.RoundXPAwarded, SharedRoundXP, _participatingPlayerIds.Count);
        }
    }
}
