using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    /// <summary>
    /// Regression tests for the skill-tree data (GDD section 7): every node
    /// definition is sane, ids are unique and lookups work, and the total cost to
    /// max the whole tree is pinned to a known value so an accidental change to
    /// the tree's economy doesn't slip through unnoticed.
    ///
    /// Run with `dotnet test` from the Tests folder -- no Godot engine required,
    /// since SkillTreeData.cs has zero GodotSharp dependency (the actual
    /// gameplay effects it powers live in SkillTreeEffects.cs instead, which
    /// does depend on Godot/PlayerStats and isn't unit-tested here).
    /// </summary>
    public class SkillTreeDataTests
    {
        [Fact]
        public void AllNodes_IsNotEmpty()
        {
            Assert.NotEmpty(SkillTreeData.AllNodes);
        }

        [Theory]
        [MemberData(nameof(AllNodeIds))]
        public void EveryNode_HasPositiveMaxRankAndCost(string nodeId)
        {
            var node = SkillTreeData.Find(nodeId);
            Assert.NotNull(node);
            Assert.True(node.MaxRank > 0, $"{nodeId} should have a positive MaxRank");
            Assert.True(node.CostPerRank > 0, $"{nodeId} should have a positive CostPerRank");
        }

        [Fact]
        public void AllNodeIds_AreUnique()
        {
            var ids = SkillTreeData.AllNodes.Select(n => n.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
        }

        [Fact]
        public void Find_ReturnsMatchingNode_ForKnownId()
        {
            var node = SkillTreeData.Find("vitality");
            Assert.NotNull(node);
            Assert.Equal("vitality", node.Id);
        }

        [Fact]
        public void Find_ReturnsNull_ForUnknownId()
        {
            Assert.Null(SkillTreeData.Find("not_a_real_node"));
        }

        [Fact]
        public void TotalCostToMaxEverything_MatchesExpectedValue()
        {
            // Explicit regression guard: 3+3+3+2+2 nodes at 1 point/rank, plus
            // scholar at 2 points/rank * 2 ranks = 13 + 4 = 17. If this fails after
            // deliberately changing the tree, that's expected -- update the
            // expected value below along with it.
            Assert.Equal(17, SkillTreeData.TotalCostToMaxEverything());
        }

        public static System.Collections.Generic.IEnumerable<object[]> AllNodeIds()
        {
            foreach (var node in SkillTreeData.AllNodes)
            {
                yield return new object[] { node.Id };
            }
        }
    }
}
