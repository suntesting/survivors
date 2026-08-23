using Xunit;

namespace Survivors.Tests
{
    /// <summary>
    /// Regression tests for the round-mode math resolved in the GDD (sections
    /// 3.1 and 9.1): the 33%/100% spawn-rate multipliers (replacing the
    /// originally-stated but arithmetically-inconsistent 25%/50%) and the
    /// 30-second upgrade cadence with doubled payloads on Fast/Blitz so every
    /// mode nets exactly 40 upgrades per player.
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

        [Theory]
        [InlineData(RoundMode.Standard, 40)]
        [InlineData(RoundMode.Fast, 30)]
        [InlineData(RoundMode.Blitz, 20)]
        public void InterruptionCount_MatchesGdd(RoundMode mode, int expectedInterruptions)
        {
            Assert.Equal(expectedInterruptions, RoundModeMath.InterruptionCount(mode));
        }

        [Theory]
        [InlineData(RoundMode.Standard)]
        [InlineData(RoundMode.Fast)]
        [InlineData(RoundMode.Blitz)]
        public void TotalUpgradesPerRound_IsAlways40_RegardlessOfMode(RoundMode mode)
        {
            // GDD 3.1: the whole point of the doubled-payload design is that every
            // mode nets exactly 40 upgrades per player over a full round.
            Assert.Equal(40, RoundModeMath.TotalUpgradesPerRound(mode));
        }

        [Fact]
        public void Fast_DoublesExactlyEveryThirdInterruption()
        {
            for (int i = 1; i <= RoundModeMath.InterruptionCount(RoundMode.Fast); i++)
            {
                int expected = (i % 3 == 0) ? 2 : 1;
                Assert.Equal(expected, RoundModeMath.UpgradesForInterruption(RoundMode.Fast, i));
            }
        }

        [Fact]
        public void Blitz_AlwaysDoubles()
        {
            for (int i = 1; i <= RoundModeMath.InterruptionCount(RoundMode.Blitz); i++)
            {
                Assert.Equal(2, RoundModeMath.UpgradesForInterruption(RoundMode.Blitz, i));
            }
        }

        [Fact]
        public void Standard_NeverDoubles()
        {
            for (int i = 1; i <= RoundModeMath.InterruptionCount(RoundMode.Standard); i++)
            {
                Assert.Equal(1, RoundModeMath.UpgradesForInterruption(RoundMode.Standard, i));
            }
        }
    }
}
