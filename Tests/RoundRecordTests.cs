using Xunit;

namespace Survivors.Tests
{
    public class RoundRecordTests
    {
        [Fact]
        public void NewRecord_IsEmpty()
        {
            var record = new RoundRecord();
            Assert.Equal(0, record.TotalKills);
            Assert.Equal(0, record.Kills(EnemyKind.Brute));
            Assert.Equal("None", record.UpgradeList);
        }

        [Fact]
        public void Kills_AreCountedByKind()
        {
            var record = new RoundRecord();
            record.AddKill(EnemyKind.Walker);
            record.AddKill(EnemyKind.Walker);
            record.AddKill(EnemyKind.Brute);
            Assert.Equal(2, record.Kills(EnemyKind.Walker));
            Assert.Equal(0, record.Kills(EnemyKind.Runner));
            Assert.Equal(1, record.Kills(EnemyKind.Brute));
            Assert.Equal(3, record.TotalKills);
        }

        [Fact]
        public void RepeatedUpgrades_AreGrouped_InTheOrderFirstTaken()
        {
            var record = new RoundRecord();
            foreach (string name in new[] { "Thick Skin", "Extra Turret", "Thick Skin" }) record.AddUpgrade(name);
            Assert.Equal("Thick Skin x2, Extra Turret", record.UpgradeList);
        }

        [Theory]
        [InlineData(0f, "0:00")]
        [InlineData(65.9f, "1:05")]
        [InlineData(1200f, "20:00")]
        [InlineData(-1f, "0:00")]
        public void Time_IsMinutesAndSeconds(float seconds, string expected) =>
            Assert.Equal(expected, RoundRecord.FormatTime(seconds));

        [Theory]
        [InlineData(9, 0)]
        [InlineData(10, 1)]
        [InlineData(57, 5)]
        public void SkillPoints_AreEarnedPerFullTenXP(int xp, int expected) =>
            Assert.Equal(expected, SkillTreeData.PointsFor(xp));
    }
}
