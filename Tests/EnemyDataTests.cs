using System;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class EnemyDataTests
    {
        private const float PlayerBaseSpeed = 6f; // PlayerStats.MoveSpeed

        [Fact]
        public void EveryEnemy_IsTallEnoughToShoot()
        {
            const float bulletRadius = 0.12f;
            var all = Enum.GetValues<StageId>().SelectMany(s => Enum.GetValues<EnemyKind>().Select(k => EnemyData.Of(s, k))).ToList();
            var halves = all.Where(e => e.Move == EnemyMove.Split).Select(EnemyData.FragmentOf);
            Assert.All(all.Concat(halves), e => Assert.True(e.Height >= ArenaLayout.ShotHeight + bulletRadius, e.Name));
        }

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
        public void EveryStage_HasThreeEnemiesOfItsOwn()
        {
            var names = Enum.GetValues<StageId>().SelectMany(Cast).Select(e => e.Name).ToList();
            Assert.Equal(18, names.Distinct().Count());
        }

        [Fact]
        public void EveryLaterStage_HasASpecialMove() =>
            Assert.All(Enum.GetValues<StageId>().Where(s => s != StageId.Zombies),
                s => Assert.Contains(Cast(s), e => e.Move != EnemyMove.None));

        [Fact]
        public void Shots_AreSlowEnoughToDodge_AndDoDamage() =>
            Assert.All(Enum.GetValues<StageId>().SelectMany(Cast).Where(e => e.Move == EnemyMove.Shoot), e =>
            {
                Assert.InRange(e.ShotSpeed, 3f, 8f);
                Assert.InRange(e.ShotDamage, 1f, 20f);
            });

        [Fact]
        public void EachStage_IsTougherThanTheOneBefore()
        {
            var stages = Enum.GetValues<StageId>();
            foreach (var (before, after) in stages.Zip(stages.Skip(1)))
            {
                Assert.True(TotalHealth(after) > TotalHealth(before), after.ToString());
                Assert.True(Cast(after).Sum(e => e.ContactDamage) > Cast(before).Sum(e => e.ContactDamage), after.ToString());
            }
        }

        [Fact]
        public void Fragments_DontSplitAgain_AndKeepTheRewardSensible()
        {
            var slime = EnemyData.Of(StageId.Fantasy, EnemyKind.Walker);
            var half = EnemyData.FragmentOf(slime);
            Assert.Equal(EnemyMove.Split, slime.Move);
            Assert.Equal(EnemyMove.None, half.Move);
            Assert.True(half.MoveSpeed < PlayerBaseSpeed);
            Assert.InRange(slime.XPReward + 2 * half.XPReward, 7, 9); // between its neighbours' walkers
        }

        private static EnemyStats[] Cast(StageId stage) =>
            Enum.GetValues<EnemyKind>().Select(k => EnemyData.Of(stage, k)).ToArray();

        private static float TotalHealth(StageId stage) => Cast(stage).Sum(e => e.MaxHealth);

        [Fact]
        public void EveryEnemy_CanBeOutrun() =>
            Assert.All(Enum.GetValues<StageId>().SelectMany(s => Enum.GetValues<EnemyKind>().Select(k => EnemyData.Of(s, k))),
                e => Assert.True(e.MoveSpeed < PlayerBaseSpeed, e.Name));
    }
}
