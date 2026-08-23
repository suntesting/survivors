namespace Survivors
{
    /// <summary>
    /// The three round modes from the GDD (section 9.1): Standard, Fast, and Blitz.
    /// Lives here (not in GameModeConfig.cs) specifically so this whole file has
    /// ZERO dependency on GodotSharp -- see the class doc below.
    /// </summary>
    public enum RoundMode
    {
        Standard,
        Fast,
        Blitz
    }

    /// <summary>
    /// Pure, Godot-independent math for the round-mode system (GDD sections 3.1
    /// and 9.1: the resolved 33%/100% spawn-rate multipliers and the 30-second
    /// upgrade cadence with doubled payloads on Fast/Blitz so every mode nets
    /// exactly 40 upgrades per player).
    ///
    /// This class deliberately has no `using Godot;` and no engine dependency at
    /// all, so it can be exercised by plain `dotnet test` in
    /// Tests/Survivors.Tests.csproj without booting the Godot engine. That's the
    /// whole point of splitting it out of GameModeConfig.cs (the Node-based
    /// autoload, which now just delegates to this for its actual numbers) --
    /// this is exactly the kind of subtle math a future code change could
    /// silently break, and it's cheap to regression-test in isolation.
    /// </summary>
    public static class RoundModeMath
    {
        public const float StandardRoundSeconds = 1200f; // 20:00
        public const float FastRoundSeconds = 900f;      // 15:00
        public const float BlitzRoundSeconds = 600f;      // 10:00

        public const float UpgradeIntervalSeconds = 30f;

        public static float RoundLengthSeconds(RoundMode mode) => mode switch
        {
            RoundMode.Standard => StandardRoundSeconds,
            RoundMode.Fast => FastRoundSeconds,
            RoundMode.Blitz => BlitzRoundSeconds,
            _ => StandardRoundSeconds
        };

        /// <summary>Derived exactly from the round-length ratio (GDD 9.1) so the same total enemy count finishes spawning right as the round clock runs out.</summary>
        public static float SpawnRateMultiplier(RoundMode mode) =>
            StandardRoundSeconds / RoundLengthSeconds(mode);

        /// <summary>How many 30-second interruptions occur across a full round of this mode.</summary>
        public static int InterruptionCount(RoundMode mode) =>
            (int)(RoundLengthSeconds(mode) / UpgradeIntervalSeconds);

        /// <summary>
        /// How many upgrade choices to grant at a given interruption index
        /// (1-based). GDD section 3.1:
        ///   Standard: always 1.                    (40 interruptions x 1 = 40 total)
        ///   Fast:     2 on every 3rd interruption.  (20x1 + 10x2 = 40 total)
        ///   Blitz:    always 2.                     (20 interruptions x 2 = 40 total)
        /// </summary>
        public static int UpgradesForInterruption(RoundMode mode, int interruptionIndex) => mode switch
        {
            RoundMode.Standard => 1,
            RoundMode.Fast => interruptionIndex % 3 == 0 ? 2 : 1,
            RoundMode.Blitz => 2,
            _ => 1
        };

        /// <summary>Total upgrades a player gets across a full round of this mode -- should always be 40, by design (GDD 3.1).</summary>
        public static int TotalUpgradesPerRound(RoundMode mode)
        {
            int total = 0;
            int count = InterruptionCount(mode);
            for (int i = 1; i <= count; i++)
            {
                total += UpgradesForInterruption(mode, i);
            }
            return total;
        }
    }
}
