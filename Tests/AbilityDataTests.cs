using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class AbilityDataTests
    {
        [Fact]
        public void Abilities_HaveUniqueIdsAndKeys_ThatDoNotClashWithMovement()
        {
            Assert.Equal(AbilityData.All.Count, AbilityData.All.Select(a => a.Id).Distinct().Count());
            Assert.Equal(AbilityData.All.Count, AbilityData.All.Select(a => a.Key).Distinct().Count());
            Assert.DoesNotContain(AbilityData.All, a => "WASD ".Contains(a.Key));
            Assert.All(AbilityData.All, a => Assert.True(a.CooldownSeconds > 0));
        }

        [Fact]
        public void Turret_RunsOutBeforeTheNextIsReady() =>
            Assert.True(AbilityData.TurretSeconds < AbilityData.All.Single(a => a.Id == AbilityData.Turret).CooldownSeconds);

        [Fact]
        public void Trap_SlowsButNeverStopsEnemies() => Assert.InRange(AbilityData.TrapSpeedFactor, 0.1f, 0.9f);

        [Fact]
        public void Slots_KeepTheirNumbers_WithTheGrenadeLast() =>
            Assert.Equal("QERF", new string(AbilityData.All.Select(a => a.Key).ToArray()));

        [Fact]
        public void Grenade_ClearsACrowd_ButNotABrute()
        {
            Assert.True(AbilityData.GrenadeDamage >= EnemyData.Of(StageId.Zombies, EnemyKind.Walker).MaxHealth);
            Assert.True(AbilityData.GrenadeDamage < EnemyData.Of(StageId.Zombies, EnemyKind.Brute).MaxHealth);
        }

        [Fact]
        public void Grenade_CannotBlowUpThePlayersOwnFeet() =>
            Assert.True(AbilityData.GrenadeRange > AbilityData.GrenadeRadius);
    }
}
