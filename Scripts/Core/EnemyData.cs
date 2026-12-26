using System;
using System.Collections.Generic;

namespace Survivors
{
    public enum EnemyKind
    {
        Walker,
        Runner,
        Brute
    }

    /// <summary>What an enemy does besides walking up and hitting.</summary>
    public enum EnemyMove
    {
        None,
        Leap,
        Shoot,
        Split,
        Blink
    }

    /// <summary>
    /// Balance numbers for one kind of enemy. PushFactor is how much of a shove it
    /// feels. Radius and Height are its collision capsule.
    /// </summary>
    public sealed record EnemyStats(
        float MaxHealth, float MoveSpeed, float ContactDamage, float AttackInterval,
        int XPReward, float Radius, float Height, float PushFactor,
        string Name = "Zombie", EnemyMove Move = EnemyMove.None);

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

        /// <summary>
        /// Every stage fills the same three roles with its own monsters: Walker is the
        /// common one, Runner the fast one and Brute the big one.
        /// </summary>
        private static readonly Dictionary<StageId, (EnemyStats Walker, EnemyStats Runner, EnemyStats Brute)> Casts = new()
        {
            [StageId.Zombies] = (Walker with { Name = "Walker" }, Runner with { Name = "Runner" }, Brute with { Name = "Brute" }),
            [StageId.Nightfall] = (Walker with { Name = "Vampire" }, Runner with { Name = "Werewolf" }, Brute with { Name = "Elder Vampire" }),
            [StageId.Robots] = (Walker with { Name = "Drone" }, Runner with { Name = "Buzzsaw" }, Brute with { Name = "Loader" }),
            [StageId.Fantasy] = (Walker with { Name = "Slime" }, Runner with { Name = "Gryphon" }, Brute with { Name = "Troll" }),
            [StageId.Aliens] = (Walker with { Name = "Little Green Man" }, Runner with { Name = "Saucer" }, Brute with { Name = "Mothership Guard" }),
            [StageId.Cosmic] = (Walker with { Name = "Fish-man" }, Runner with { Name = "Eel" }, Brute with { Name = "Tentacle Horror" })
        };

        public static EnemyStats Of(StageId stage, EnemyKind kind) => kind switch
        {
            EnemyKind.Runner => Casts[stage].Runner,
            EnemyKind.Brute => Casts[stage].Brute,
            _ => Casts[stage].Walker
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
