using System;

namespace Survivors
{
    public enum EnemyKind
    {
        Walker,
        Runner,
        Brute
    }

    /// <summary>
    /// Balance numbers for one kind of enemy. PushFactor is how much of a shove it
    /// feels. Radius and Height are its collision capsule.
    /// </summary>
    public sealed record EnemyStats(
        float MaxHealth, float MoveSpeed, float ContactDamage, float AttackInterval,
        int XPReward, float Radius, float Height, float PushFactor);

    /// <summary>
    /// Stats for each enemy, and which ones appear as a round goes on (GDD section
    /// 8). No Godot dependency, so it's checked by Tests/EnemyDataTests.cs.
    /// </summary>
    public static class EnemyData
    {
        // Fractions of the round, so short test rounds show every enemy too.
        private const float RunnersFrom = 0.05f, BrutesFrom = 0.12f;

        private static readonly EnemyStats Walker = new(30f, 3.2f, 10f, 1.0f, 5, 0.4f, 1.6f, 1f);
        private static readonly EnemyStats Runner = new(14f, 5.4f, 7f, 0.8f, 6, 0.35f, 1.5f, 1.2f);
        private static readonly EnemyStats Brute = new(170f, 2.1f, 28f, 1.6f, 30, 0.7f, 2.5f, 0.4f);

        public static EnemyStats Of(EnemyKind kind) => kind switch
        {
            EnemyKind.Runner => Runner,
            EnemyKind.Brute => Brute,
            _ => Walker
        };

        /// <summary>Share of new enemies that are this kind, at this fraction (0-1) of the round.</summary>
        public static float Share(EnemyKind kind, float roundFraction)
        {
            float runners = Ramp(roundFraction, RunnersFrom, 0.12f, 0.35f);
            float brutes = Ramp(roundFraction, BrutesFrom, 0.05f, 0.15f);
            return kind switch
            {
                EnemyKind.Runner => runners,
                EnemyKind.Brute => brutes,
                _ => 1f - runners - brutes
            };
        }

        /// <summary>Picks a kind from a random roll between 0 and 1.</summary>
        public static EnemyKind Pick(float roundFraction, float roll)
        {
            float brutes = Share(EnemyKind.Brute, roundFraction);
            if (roll < brutes) return EnemyKind.Brute;
            return roll < brutes + Share(EnemyKind.Runner, roundFraction) ? EnemyKind.Runner : EnemyKind.Walker;
        }

        // Nothing before `from`, then `first` rising steadily to `last` at the end of the round.
        private static float Ramp(float fraction, float from, float first, float last) =>
            fraction < from ? 0f : first + (last - first) * Math.Clamp((fraction - from) / (1f - from), 0f, 1f);
    }
}
