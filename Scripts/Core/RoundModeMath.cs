namespace Survivors
{
    /// <summary>
    /// The three round modes from the GDD (section 9.1): Standard, Fast, and Blitz.
    /// </summary>
    public enum RoundMode
    {
        Standard,
        Fast,
        Blitz
    }

    /// <summary>
    /// Round length and spawn rate of each mode (GDD section 9.1). The spawn rate follows from the length, so
    /// every mode sends out the same number of enemies. No Godot dependency; checked by Tests/RoundModeMathTests.cs.
    /// </summary>
    public static class RoundModeMath
    {
        public const float StandardRoundSeconds = 1200f; // 20:00
        public const float FastRoundSeconds = 900f;      // 15:00
        public const float BlitzRoundSeconds = 600f;      // 10:00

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
    }
}
