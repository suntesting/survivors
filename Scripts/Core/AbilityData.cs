using System.Collections.Generic;

namespace Survivors
{
    /// <summary>One skill as shown on the ability bar.</summary>
    public sealed record AbilityInfo(string Id, string Name, char Key, float CooldownSeconds);

    /// <summary>
    /// Every number that balances the skills (GDD section 6), in one
    /// place. Damage is multiplied by the player's damage upgrades. No Godot
    /// dependency, so it's checked by Tests/AbilityDataTests.cs.
    /// </summary>
    public static class AbilityData
    {
        public const string Turret = "turret", SpikeTrap = "spike_trap", Shockwave = "shockwave", Grenade = "grenade";

        /// <summary>In slot order.</summary>
        public static readonly IReadOnlyList<AbilityInfo> All = new AbilityInfo[]
        {
            new(Turret, "Turret", 'Q', 20f),
            new(SpikeTrap, "Spike trap", 'E', 9f),
            new(Shockwave, "Shockwave", 'R', 12f),
            new(Grenade, "Grenade", 'F', 10f) // only with the skill tree's Frag Grenade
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

        public const float GrenadeRange = 6f;
        public const float GrenadeArcHeight = 2.2f;
        public const float GrenadeFlightSeconds = 0.6f;
        /// <summary>How long it lies there before going off.</summary>
        public const float GrenadeFuseSeconds = 0.45f;
        public const float GrenadeRadius = 3.5f;
        public const float GrenadeDamage = 60f;
    }
}
