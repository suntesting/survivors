using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// What happened in one round, for the summary screen. No Godot dependency, so
    /// it's checked by Tests/RoundRecordTests.cs.
    /// </summary>
    public sealed class RoundRecord
    {
        private readonly Dictionary<EnemyKind, int> _kills = new();
        private readonly List<string> _upgrades = new();

        public void AddKill(EnemyKind kind) => _kills[kind] = Kills(kind) + 1;

        public void AddUpgrade(string name) => _upgrades.Add(name);

        public int Kills(EnemyKind kind) => _kills.GetValueOrDefault(kind);

        public int TotalKills => _kills.Values.Sum();

        /// <summary>Upgrades in the order first taken, such as "Thick Skin x2, Extra Turret".</summary>
        public string UpgradeList => _upgrades.Count == 0
            ? "None"
            : string.Join(", ", _upgrades.GroupBy(name => name).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key));

        /// <summary>Whole seconds as minutes and seconds, such as 4:05.</summary>
        public static string FormatTime(float seconds)
        {
            int whole = Math.Max(0, (int)seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
