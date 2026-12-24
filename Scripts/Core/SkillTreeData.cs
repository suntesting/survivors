using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// Pure data definition of the skill tree (GDD section 7): node ids, display
    /// info, max rank, and cost per rank. Deliberately has zero Godot dependency
    /// (no `using Godot;`, no reference to PlayerStats) so the point-economy
    /// rules can be unit-tested in isolation -- see Tests/SkillTreeDataTests.cs.
    /// The actual per-rank gameplay effects live in SkillTreeEffects.cs instead,
    /// which does depend on PlayerStats/Godot and is deliberately kept separate.
    ///
    /// Alpha ships one flat tree matching the GDD's "general" tree (there's only
    /// one class so far, so there's no separate per-class tree yet -- see GDD
    /// section 7). The XP-per-skill-point conversion rate below is a placeholder:
    /// the GDD says XP converts to skill points but doesn't specify a rate.
    /// </summary>
    public class SkillNodeDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string Description;
        public readonly int MaxRank;
        public readonly int CostPerRank;

        public SkillNodeDefinition(string id, string displayName, string description, int maxRank, int costPerRank)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            MaxRank = maxRank;
            CostPerRank = costPerRank;
        }
    }

    public static class SkillTreeData
    {
        /// <summary>Alpha placeholder conversion rate: every 10 round XP = 1 skill point. Tune freely -- nothing else depends on the exact number.</summary>
        public const int XPPerSkillPoint = 10;

        /// <summary>Skill points that a round's XP is worth.</summary>
        public static int PointsFor(int roundXP) => roundXP / XPPerSkillPoint;

        public static readonly IReadOnlyList<SkillNodeDefinition> AllNodes = new List<SkillNodeDefinition>
        {
            new("vitality", "Vitality", "+15 max health per rank", maxRank: 3, costPerRank: 1),
            new("swift", "Swift", "+5% move speed per rank", maxRank: 3, costPerRank: 1),
            new("marksmanship", "Marksmanship", "+10% weapon damage per rank", maxRank: 3, costPerRank: 1),
            new("reflexes", "Reflexes", "-8% dodge cooldown per rank", maxRank: 2, costPerRank: 1),
            new("trigger_discipline", "Trigger Discipline", "+8% fire rate per rank", maxRank: 2, costPerRank: 1),
            new("scholar", "Scholar", "+10% XP gain per rank", maxRank: 2, costPerRank: 2),
        };

        public static SkillNodeDefinition Find(string id) =>
            AllNodes.FirstOrDefault(n => n.Id == id);

        /// <summary>Total skill points needed to fully max every node -- useful for the UI ("X / Y spent") and as a regression check.</summary>
        public static int TotalCostToMaxEverything() =>
            AllNodes.Sum(n => n.MaxRank * n.CostPerRank);
    }
}
