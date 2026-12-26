using System;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class StageDataTests
    {
        [Fact]
        public void Stages_AreInOrder_AndTenPointsApart()
        {
            Assert.Equal(Enum.GetValues<StageId>(), StageData.All.Select(s => s.Id));
            Assert.Equal(Enumerable.Range(0, StageData.All.Count).Select(i => i * 10), StageData.All.Select(s => s.PointsToUnlock));
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(9, 1)]
        [InlineData(10, 2)]
        [InlineData(50, 6)]
        public void Stages_OpenAsPointsAreInvested(int invested, int open) =>
            Assert.Equal(open, StageData.All.Count(s => StageData.IsUnlocked(s.Id, invested)));

        [Fact]
        public void NewlyUnlocked_IsOnlyReportedOnTheWayPast()
        {
            Assert.Null(StageData.NewlyUnlocked(8, 9));
            Assert.Equal(StageId.Nightfall, StageData.NewlyUnlocked(8, 12)!.Id);
            Assert.Null(StageData.NewlyUnlocked(10, 11));
        }
    }

    public class LevelProgressTests
    {
        [Fact]
        public void FillingTheBar_GainsALevel_AndKeepsTheRest()
        {
            var progress = new LevelProgress();
            Assert.Equal(0, progress.Add(progress.XPForNextLevel - 1));
            Assert.Equal(1, progress.Add(4));
            Assert.Equal((2, 3), (progress.Level, progress.XP));
        }

        [Fact]
        public void OneBigCoin_CanGainSeveralLevels()
        {
            var progress = new LevelProgress();
            int cost = LevelProgress.CostOf(1) + LevelProgress.CostOf(2) + LevelProgress.CostOf(3);
            Assert.Equal(3, progress.Add(cost));
            Assert.Equal((4, 0), (progress.Level, progress.XP));
        }

        // Plays out the spawner's schedule, with 85% of the coins picked up.
        [Fact]
        public void AFullRound_GivesAboutFortyLevels()
        {
            var progress = new LevelProgress();
            double value = 0;
            for (float t = 0; t < RoundModeMath.StandardRoundSeconds;)
            {
                float fraction = t / RoundModeMath.StandardRoundSeconds;
                value += Enum.GetValues<EnemyKind>().Sum(k => EnemyData.Share(k, fraction) * EnemyData.Of(StageId.Zombies, k).XPReward);
                t += 2.5f + (0.6f - 2.5f) * fraction; // EnemySpawner's baseline intervals
            }
            progress.Add((int)(value * 0.85));
            Assert.InRange(progress.Level, 35, 45);
        }
    }
}
