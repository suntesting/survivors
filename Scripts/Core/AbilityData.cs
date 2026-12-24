using System.Collections.Generic;

namespace Survivors
{
    /// <summary>One deployable skill as shown on the ability bar.</summary>
    public sealed record AbilityInfo(string Id, string Name, char Key, float CooldownSeconds);

    /// <summary>
    /// Every number that balances the deployable skills (GDD section 6), in one
    /// place. Damage is multiplied by the player's damage upgrades. No Godot
    /// dependency, so it's checked by Tests/AbilityDataTests.cs.
    /// </summary>
    public static class AbilityData
    {
        public const string Turret = "turret", SpikeTrap = "spike_trap", Shockwave = "shockwave";

        /// <summary>In slot order.</summary>
        public static readonly IReadOnlyList<AbilityInfo> All = new AbilityInfo[]
        {
            new(Turret, "Turret", 'Q', 20f),
            new(SpikeTrap, "Spike trap", 'E', 9f),
            new(Shockwave, "Shockwave", 'R', 12f)
        };

        public const float TurretSeconds = 12f;
        public const float TurretRange = 9f;
        public const float TurretShotInterval = 0.35f;
        public const float TurretDamage = 6f;

        public const float TrapSeconds = 15f;
        public const float TrapRadius = 1.7f;
        public const float TrapTickSeconds = 0.6f;
        public const float TrapDamage = 7f;
        public const float TrapSpeedFactor = 0.45f;

        public const float ShockwaveRadius = 5f;
        public const float ShockwaveDamage = 10f;
        public const float ShockwavePush = 14f;
    }
}
