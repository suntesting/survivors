using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class SkillUpgradesTests
    {
        // One number per thing an upgrade can change, all of them "bigger is better".
        private static float[] Worth(SkillUpgrades s) => new[]
        {
            s.TurretCount, 1f / s.TurretShotInterval, s.TurretSeconds, s.TrapRadius, s.TrapDamage,
            s.ShockwaveRadius, s.ShockwavePush, 1f / s.CooldownFactor
        };

        public static IEnumerable<object[]> Ids => SkillUpgrades.All.Select(u => new object[] { u.Id });

        [Fact]
        public void WithoutUpgrades_SkillsUseTheirBaseNumbers()
        {
            var skills = new SkillUpgrades();
            Assert.Equal(1, skills.TurretCount);
            Assert.Equal(AbilityData.TurretShotInterval, skills.TurretShotInterval);
            Assert.Equal(AbilityData.TurretSeconds, skills.TurretSeconds);
            Assert.Equal(AbilityData.TrapRadius, skills.TrapRadius);
            Assert.Equal(AbilityData.TrapDamage, skills.TrapDamage);
            Assert.Equal(AbilityData.ShockwaveRadius, skills.ShockwaveRadius);
            Assert.Equal(AbilityData.ShockwavePush, skills.ShockwavePush);
            Assert.Equal(1f, skills.CooldownFactor);
            Assert.False(skills.ShockwaveMovesBrutes);
        }

        [Theory]
        [MemberData(nameof(Ids))]
        public void EveryRank_ImprovesOneThing_ThenRunsOut(string id)
        {
            var skills = new SkillUpgrades();
            int maxRank = SkillUpgrades.All.Single(u => u.Id == id).MaxRank;
            for (int rank = 1; rank <= maxRank; rank++)
            {
                float[] before = Worth(skills);
                Assert.True(skills.Take(id));
                float[] after = Worth(skills);
                Assert.Equal(1, before.Zip(after).Count(p => p.Second > p.First));
                Assert.Equal(before.Length - 1, before.Zip(after).Count(p => p.Second == p.First));
            }
            Assert.False(skills.Take(id));
            Assert.Equal(maxRank, skills.Rank(id));
            Assert.DoesNotContain(skills.Available, u => u.Id == id);
        }

        [Fact]
        public void ARound_CannotMaxEverything_WhenStatsAreTakenToo()
        {
            int picks = RoundModeMath.TotalUpgradesPerRound(RoundMode.Standard);
            Assert.InRange(SkillUpgrades.All.Sum(u => u.MaxRank), picks / 2, picks);
        }
    }
}
