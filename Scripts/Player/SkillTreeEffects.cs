namespace Survivors
{
    /// <summary>
    /// Applies the GAMEPLAY EFFECT of each skill-tree node's current rank onto a
    /// fresh PlayerStats at the start of a round (GDD section 7). Kept separate
    /// from SkillTreeData.cs (the pure id/cost/maxRank data) specifically so
    /// that file can stay Godot-independent and unit-testable -- this one can't
    /// be, since it touches PlayerStats.
    ///
    /// Recomputed fresh from the current rank each round (not applied
    /// incrementally rank-by-rank over time), so there's no floating-point
    /// compounding to worry about across repeated rounds.
    /// </summary>
    public static class SkillTreeEffects
    {
        public static void ApplyPersistentBonuses(PlayerStats stats, SaveManager save)
        {
            int vitality = save.GetRank("vitality");
            int swift = save.GetRank("swift");
            int marksmanship = save.GetRank("marksmanship");
            int reflexes = save.GetRank("reflexes");
            int triggerDiscipline = save.GetRank("trigger_discipline");

            if (vitality > 0) stats.IncreaseMaxHealth(15f * vitality);
            stats.MoveSpeed *= 1f + 0.05f * swift;
            stats.DamageMultiplier *= 1f + 0.10f * marksmanship;
            stats.DodgeCooldownSeconds *= 1f - 0.08f * reflexes;
            stats.FireRateMultiplier *= 1f + 0.08f * triggerDiscipline;
            stats.CooldownMultiplier *= 1f - 0.04f * save.GetRank("tinkerer");
            stats.PickupRange *= 1f + 0.30f * save.GetRank("magnet");

            // Abilities.
            if (save.GetRank("piercing") > 0) stats.ShotPierce = 1;
            if (save.GetRank("double_roll") > 0) stats.DodgeCharges = 2;
            if (save.GetRank("second_wind") > 0) stats.HasSecondWind = true;
            if (save.GetRank("head_start") > 0) stats.Skills.Take(SkillUpgrades.TurretCountId);
            if (save.GetRank("grenade") > 0) stats.HasGrenade = true;

            // "scholar" (XP gain) isn't a PlayerStats field -- XPManager consults
            // SaveManager.XPGainMultiplier directly whenever XP is granted.
        }
    }
}
