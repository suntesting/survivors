using System;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class EnemyDataTests
    {
        private const float PlayerBaseSpeed = 6f; // PlayerStats.MoveSpeed

        [Fact]
        public void RoundsOpenWithWalkersOnly()
        {
            for (float roll = 0f; roll <= 1f; roll += 0.05f) Assert.Equal(EnemyKind.Walker, EnemyData.Pick(0f, roll));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.1f)]
        [InlineData(0.5f)]
        [InlineData(1f)]
        public void Shares_AddUpToOne_AndMatchWhatIsPicked(float fraction)
        {
            var kinds = Enum.GetValues<EnemyKind>();
            Assert.Equal(1f, kinds.Sum(k => EnemyData.Share(k, fraction)), 3);
            const int rolls = 10000;
            var picked = Enumerable.Range(0, rolls).Select(i => EnemyData.Pick(fraction, (i + 0.5f) / rolls)).ToList();
            foreach (var kind in kinds)
            {
                Assert.Equal(EnemyData.Share(kind, fraction), picked.Count(k => k == kind) / (float)rolls, 2);
            }
        }

        [Fact]
        public void RunnersAndBrutes_BecomeMoreCommon()
        {
            foreach (var kind in new[] { EnemyKind.Runner, EnemyKind.Brute })
            {
                Assert.True(EnemyData.Share(kind, 0.2f) > 0f);
                Assert.True(EnemyData.Share(kind, 1f) > EnemyData.Share(kind, 0.2f));
            }
        }

        [Fact]
        public void EveryEnemy_CanBeOutrun() =>
            Assert.All(Enum.GetValues<StageId>().SelectMany(s => Enum.GetValues<EnemyKind>().Select(k => EnemyData.Of(s, k))),
                e => Assert.True(e.MoveSpeed < PlayerBaseSpeed, e.Name));
    }
}
