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
    /// feels. Radius and Height are its collision capsule. MoveCooldown is the time between
    /// special moves; the Shot numbers are for Shoot, with ShotSpread in degrees from first to last.
    /// </summary>
    public sealed record EnemyStats(
        float MaxHealth, float MoveSpeed, float ContactDamage, float AttackInterval,
        int XPReward, float Radius, float Height, float PushFactor,
        string Name = "Zombie", EnemyMove Move = EnemyMove.None, float MoveCooldown = 5f,
        int Shots = 1, float ShotSpread = 0f, float ShotDamage = 0f, float ShotSpeed = 6.5f);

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
            [StageId.Nightfall] = (
                Walker with { Name = "Vampire", MaxHealth = 38f, MoveSpeed = 3.3f, ContactDamage = 11f, XPReward = 6 },
                Runner with { Name = "Werewolf", MaxHealth = 20f, ContactDamage = 9f, XPReward = 7, Move = EnemyMove.Leap, MoveCooldown = 4.5f },
                Brute with { Name = "Elder Vampire", MaxHealth = 210f, MoveSpeed = 2.2f, ContactDamage = 30f, XPReward = 34, Move = EnemyMove.Blink, MoveCooldown = 6f }),
            [StageId.Robots] = (
                Walker with { Name = "Scrapbot", MaxHealth = 46f, MoveSpeed = 3.1f, ContactDamage = 12f, XPReward = 7 },
                Runner with { Name = "Buzzsaw", MaxHealth = 24f, MoveSpeed = 5.5f, ContactDamage = 10f, XPReward = 8, Move = EnemyMove.Leap, MoveCooldown = 5f },
                Brute with { Name = "Loader", MaxHealth = 250f, ContactDamage = 32f, XPReward = 36, Move = EnemyMove.Shoot, MoveCooldown = 4.5f,
                    Shots = 3, ShotSpread = 36f, ShotDamage = 12f }),
            [StageId.Fantasy] = (
                Walker with { Name = "Slime", MaxHealth = 42f, MoveSpeed = 3.3f, ContactDamage = 13f, XPReward = 4, Height = 1.3f, Move = EnemyMove.Split },
                Runner with { Name = "Gryphon", MaxHealth = 30f, MoveSpeed = 5.5f, ContactDamage = 12f, XPReward = 9, Move = EnemyMove.Leap, MoveCooldown = 4f },
                Brute with { Name = "Troll", MaxHealth = 320f, MoveSpeed = 2.4f, ContactDamage = 36f, XPReward = 38 }),
            [StageId.Aliens] = (
                Walker with { Name = "Little Green Man", MaxHealth = 52f, MoveSpeed = 3.2f, ContactDamage = 13f, XPReward = 9, Move = EnemyMove.Shoot, MoveCooldown = 6f,
                    ShotDamage = 10f },
                Runner with { Name = "Saucer", MaxHealth = 36f, MoveSpeed = 5.5f, ContactDamage = 13f, XPReward = 10, Move = EnemyMove.Blink, MoveCooldown = 6f },
                Brute with { Name = "Tripod", MaxHealth = 340f, MoveSpeed = 2.3f, ContactDamage = 38f, XPReward = 42, Move = EnemyMove.Shoot, MoveCooldown = 5f,
                    Shots = 5, ShotSpread = 70f, ShotDamage = 14f }),
            [StageId.Cosmic] = (
                Walker with { Name = "Fish-man", MaxHealth = 64f, MoveSpeed = 3.5f, ContactDamage = 15f, XPReward = 10 },
                Runner with { Name = "Eel", MaxHealth = 42f, MoveSpeed = 5.7f, ContactDamage = 14f, XPReward = 11, Move = EnemyMove.Leap, MoveCooldown = 3.5f },
                Brute with { Name = "Tentacle Horror", MaxHealth = 400f, MoveSpeed = 2.3f, ContactDamage = 42f, XPReward = 46, Move = EnemyMove.Shoot, MoveCooldown = 5f,
                    Shots = 10, ShotSpread = 360f, ShotDamage = 15f, ShotSpeed = 5f })
        };

        // Bullets fly at ArenaLayout.ShotHeight (0.9 m) and must hit even the smallest enemy, however small it looks.
        private const float LowestHeight = 1.1f;

        /// <summary>Each of the two small enemies left when one with Split dies. They don't split again.</summary>
        public static EnemyStats FragmentOf(EnemyStats whole) => whole with
        {
            Name = "Small " + whole.Name,
            MaxHealth = whole.MaxHealth * 0.4f,
            MoveSpeed = whole.MoveSpeed * 1.2f,
            ContactDamage = whole.ContactDamage * 0.6f,
            XPReward = whole.XPReward / 2,
            Radius = whole.Radius * 0.7f,
            Height = Math.Max(LowestHeight, whole.Height * 0.6f),
            PushFactor = whole.PushFactor * 1.3f,
            Move = EnemyMove.None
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
