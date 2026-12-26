using Xunit;

namespace Survivors.Tests
{
    /// <summary>
    /// Regression tests for the round-mode math resolved in the GDD (section 9.1): the 33%/100% spawn-rate multipliers (replacing the
    /// originally-stated but arithmetically-inconsistent 25%/50%).
    ///
    /// Run with `dotnet test` from this folder, or `dotnet test Tests` from the
    /// project root -- no Godot engine required, since RoundModeMath.cs has zero
    /// GodotSharp dependency.
    /// </summary>
    public class RoundModeMathTests
    {
        [Theory]
        [InlineData(RoundMode.Standard, 1200f)]
        [InlineData(RoundMode.Fast, 900f)]
        [InlineData(RoundMode.Blitz, 600f)]
        public void RoundLengthSeconds_MatchesGdd(RoundMode mode, float expectedSeconds)
        {
            Assert.Equal(expectedSeconds, RoundModeMath.RoundLengthSeconds(mode));
        }

        [Fact]
        public void SpawnRateMultiplier_Standard_IsOne()
        {
            Assert.Equal(1.0, (double)RoundModeMath.SpawnRateMultiplier(RoundMode.Standard), 3);
        }

        [Fact]
        public void SpawnRateMultiplier_Fast_Is33PercentFaster()
        {
            // GDD 9.1: 20:00 / 15:00 = 1.333... (33% faster) -- not the originally-stated 25%.
            Assert.Equal(4.0 / 3.0, (double)RoundModeMath.SpawnRateMultiplier(RoundMode.Fast), 3);
        }

        [Fact]
        public void SpawnRateMultiplier_Blitz_Is100PercentFaster()
        {
            // GDD 9.1: 20:00 / 10:00 = 2.0 (100% faster) -- not the originally-stated 50%.
            Assert.Equal(2.0, (double)RoundModeMath.SpawnRateMultiplier(RoundMode.Blitz), 3);
        }
    }
}
