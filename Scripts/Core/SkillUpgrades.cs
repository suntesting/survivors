using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>An upgrade to the deployable skills. It stops being offered at its top rank.</summary>
    public sealed record SkillUpgrade(string Id, string Name, string Description, int MaxRank);

    /// <summary>
    /// The skill upgrades taken so far this round, and what the skills are worth
    /// with them. Base numbers are in AbilityData. No Godot dependency, so it's
    /// checked by Tests/SkillUpgradesTests.cs.
    /// </summary>
    public sealed class SkillUpgrades
    {
        public const string TurretCountId = "turret_count", TurretRateId = "turret_rate", TurretTimeId = "turret_time",
            TrapSizeId = "trap_size", TrapDamageId = "trap_damage",
            ShockwaveSizeId = "shockwave_size", ShockwaveForceId = "shockwave_force",
            CooldownId = "skill_cooldown";

        public static readonly IReadOnlyList<SkillUpgrade> All = new SkillUpgrade[]
        {
            new(TurretCountId, "Extra Turret", "Q places one more turret", 2),
            new(TurretRateId, "Overclocked Turrets", "+25% turret fire rate", 3),
            new(TurretTimeId, "Bigger Magazines", "Turrets last 4 seconds longer", 3),
            new(TrapSizeId, "Wider Trap", "+20% spike trap size", 3),
            new(TrapDamageId, "Barbed Spikes", "+50% spike trap damage", 3),
            new(ShockwaveSizeId, "Wide Blast", "+20% shockwave reach", 3),
            new(ShockwaveForceId, "Heavy Charge", "Shockwave throws everything harder, even brutes", 1),
            new(CooldownId, "Field Engineer", "-10% cooldown on all skills", 4)
        };

        private readonly Dictionary<string, int> _ranks = All.ToDictionary(u => u.Id, _ => 0);

        public int Rank(string id) => _ranks[id];

        /// <summary>Upgrades that still have a rank left to take.</summary>
        public IEnumerable<SkillUpgrade> Available => All.Where(u => _ranks[u.Id] < u.MaxRank);

        /// <summary>Takes one more rank. Returns false if it's already at the top.</summary>
        public bool Take(string id)
        {
            if (_ranks[id] >= All.Single(u => u.Id == id).MaxRank) return false;
            _ranks[id]++;
            return true;
        }

        public int TurretCount => 1 + Rank(TurretCountId);
        public float TurretShotInterval => AbilityData.TurretShotInterval / (1f + 0.25f * Rank(TurretRateId));
        public float TurretSeconds => AbilityData.TurretSeconds + 4f * Rank(TurretTimeId);
        public float TrapRadius => AbilityData.TrapRadius * (1f + 0.2f * Rank(TrapSizeId));
        public float TrapDamage => AbilityData.TrapDamage * (1f + 0.5f * Rank(TrapDamageId));
        public float ShockwaveRadius => AbilityData.ShockwaveRadius * (1f + 0.2f * Rank(ShockwaveSizeId));
        public float ShockwavePush => AbilityData.ShockwavePush * (1f + 0.2f * Rank(ShockwaveForceId));

        /// <summary>True once the shockwave ignores how heavy an enemy is.</summary>
        public bool ShockwaveMovesBrutes => Rank(ShockwaveForceId) > 0;

        public float CooldownFactor => MathF.Pow(0.9f, Rank(CooldownId));
    }
}
