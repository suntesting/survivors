using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class SkillTreeDataTests
    {
        public static IEnumerable<object[]> PlayableClasses =>
            ClassData.All.Where(c => c.Playable).Select(c => new object[] { c.Id });

        [Fact]
        public void DefaultClass_IsPlayable() => Assert.True(ClassData.Find(ClassData.DefaultId)!.Playable);

        [Theory]
        [MemberData(nameof(PlayableClasses))]
        public void Nodes_AreSane(string classId)
        {
            var nodes = SkillTreeData.For(classId);
            Assert.NotEmpty(nodes);
            Assert.Equal(nodes.Count, nodes.Select(n => n.Id).Distinct().Count());
            Assert.All(nodes, n => Assert.True(n.MaxRank > 0 && n.CostPerRank > 0 && n.RequiresPoints >= 0));
            Assert.All(nodes.Where(n => n.IsAbility), n => Assert.Equal(1, n.MaxRank));
        }

        [Theory]
        [MemberData(nameof(PlayableClasses))]
        public void Tree_IsBigEnoughToOpenEveryStage(string classId)
        {
            int all = SkillTreeData.PointsInvested(classId, id => SkillTreeData.Find(classId, id).MaxRank);
            Assert.True(all >= StageData.All.Max(s => s.PointsToUnlock), $"only {all} points to invest");
        }

        [Theory]
        [MemberData(nameof(PlayableClasses))]
        public void EveryNode_CanBeReached(string classId)
        {
            // Buy whatever is allowed until nothing is left.
            var ranks = new Dictionary<string, int>();
            int Rank(string id) => ranks.GetValueOrDefault(id);
            SkillNodeDefinition? next;
            do
            {
                int invested = SkillTreeData.PointsInvested(classId, Rank);
                next = SkillTreeData.For(classId).FirstOrDefault(n => SkillTreeData.WhyNot(n, Rank(n.Id), invested, 999) == null);
                if (next != null) ranks[next.Id] = Rank(next.Id) + 1;
            }
            while (next != null);
            Assert.All(SkillTreeData.For(classId), n => Assert.Equal(n.MaxRank, Rank(n.Id)));
        }

        [Fact]
        public void WhyNot_ExplainsEachReason()
        {
            var node = new SkillNodeDefinition("x", "b", "X", "", 2, 3, 5);
            Assert.Equal("Maxed", SkillTreeData.WhyNot(node, 2, 99, 99));
            Assert.Equal("Invest 1 more to unlock", SkillTreeData.WhyNot(node, 0, 4, 99));
            Assert.Equal("Costs 3", SkillTreeData.WhyNot(node, 0, 5, 2));
            Assert.Null(SkillTreeData.WhyNot(node, 0, 5, 3));
        }
    }
}
