using System;

namespace Survivors
{
    /// <summary>
    /// A single pickable upgrade offered by the 30-second choice-of-3 system
    /// (GDD section 3). UpgradeManager builds these; per-class and
    /// per-weapon upgrades (GDD sections 6-7) come later.
    /// </summary>
    public class UpgradeDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string Description;
        public readonly Action<PlayerStats> Apply;

        public UpgradeDefinition(string id, string displayName, string description, Action<PlayerStats> apply)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            Apply = apply;
        }
    }
}
