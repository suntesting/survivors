using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    public enum StageId
    {
        Zombies,
        Nightfall,
        Robots,
        Fantasy,
        Aliens,
        Cosmic
    }

    public sealed record StageInfo(StageId Id, string Name, string Tagline, int PointsToUnlock);

    /// <summary>
    /// The show's stages. Each opens once enough skill points are invested in one
    /// contestant's tree. No Godot dependency.
    /// </summary>
    public static class StageData
    {
        public const int PointsPerStage = 10;

        public static readonly IReadOnlyList<StageInfo> All = new StageInfo[]
        {
            new(StageId.Zombies, "Dead City", "The undead, live from downtown", 0),
            new(StageId.Nightfall, "Nightfall Manor", "Werewolves and vampires after dark", PointsPerStage),
            new(StageId.Robots, "Scrap Works", "The factory has fired its humans", PointsPerStage * 2),
            new(StageId.Fantasy, "Slime Kingdom", "Slimes, gryphons and other fairy tales", PointsPerStage * 3),
            new(StageId.Aliens, "Area 52", "Little green men with big ray guns", PointsPerStage * 4),
            new(StageId.Cosmic, "The Drowned Deep", "Fish-men, tentacles and things best not named", PointsPerStage * 5)
        };

        public static StageInfo Of(StageId id) => All[(int)id];

        public static bool IsUnlocked(StageId id, int pointsInvested) => pointsInvested >= Of(id).PointsToUnlock;

        /// <summary>The stage that going from one investment to another opens, or null.</summary>
        public static StageInfo NewlyUnlocked(int before, int after) =>
            All.LastOrDefault(s => s.PointsToUnlock > before && s.PointsToUnlock <= after);
    }
}
