using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// One node of a class's permanent tree. RequiresPoints is how many points must
    /// already be invested in the tree. IsAbility marks one-off abilities, as
    /// opposed to stat boosts.
    /// </summary>
    public sealed record SkillNodeDefinition(
        string Id, string Branch, string DisplayName, string Description,
        int MaxRank, int CostPerRank, int RequiresPoints = 0, bool IsAbility = false);

    /// <summary>
    /// The permanent tree of each class, and what a round pays (GDD section 7).
    /// No Godot dependency, so it's checked by Tests/SkillTreeDataTests.cs. What
    /// each node does in a round is in SkillTreeEffects.cs.
    /// </summary>
    public static class SkillTreeData
    {
        /// <summary>Paid for surviving a full round, in any mode. Losing pays nothing.</summary>
        public const int PointsPerWin = 5;

        private static readonly IReadOnlyList<SkillNodeDefinition> Soldier = new SkillNodeDefinition[]
        {
            new("marksmanship", "Firepower", "Marksmanship", "+10% weapon damage per rank", 5, 1),
            new("trigger_discipline", "Firepower", "Trigger Discipline", "+8% fire rate per rank", 4, 1),
            new("piercing", "Firepower", "Piercing Rounds", "Your shots go through one enemy and hit the next", 1, 4, 8, true),

            new("vitality", "Survival", "Vitality", "+15 max health per rank", 5, 1),
            new("swift", "Survival", "Swift", "+5% move speed per rank", 4, 1),
            new("reflexes", "Survival", "Reflexes", "-8% dodge cooldown per rank", 3, 1),
            new("double_roll", "Survival", "Double Roll", "Dodge twice before the cooldown starts", 1, 3, 5, true),
            new("second_wind", "Survival", "Second Wind", "Once a round, get back up with half your health", 1, 4, 12, true),

            new("tinkerer", "Gadgets", "Tinkerer", "-4% cooldown on all skills per rank", 4, 1),
            new("magnet", "Gadgets", "Coin Magnet", "+30% coin pickup range per rank", 3, 1),
            new("scholar", "Gadgets", "Crowd Favourite", "+10% XP from coins per rank", 3, 2),
            new("head_start", "Gadgets", "Head Start", "Begin every round with a second turret", 1, 4, 10, true),
            new("grenade", "Gadgets", "Frag Grenade", "New skill on F: a grenade that clears a crowd", 1, 5, 15, true)
        };

        /// <summary>The tree of a class; empty for one that isn't playable yet.</summary>
        public static IReadOnlyList<SkillNodeDefinition> For(string classId) =>
            classId == "soldier" ? Soldier : Array.Empty<SkillNodeDefinition>();

        public static SkillNodeDefinition Find(string classId, string nodeId) =>
            For(classId).FirstOrDefault(n => n.Id == nodeId);

        /// <summary>Points invested in a tree, given the rank of each node.</summary>
        public static int PointsInvested(string classId, Func<string, int> rankOf) =>
            For(classId).Sum(n => rankOf(n.Id) * n.CostPerRank);

        /// <summary>Why the next rank can't be bought yet, or null if it can.</summary>
        public static string WhyNot(SkillNodeDefinition node, int rank, int invested, int available)
        {
            if (rank >= node.MaxRank) return "Maxed";
            if (invested < node.RequiresPoints) return $"Invest {node.RequiresPoints - invested} more to unlock";
            return available < node.CostPerRank ? $"Costs {node.CostPerRank}" : null;
        }
    }
}
