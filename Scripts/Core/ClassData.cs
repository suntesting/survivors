using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>A contestant the player can pick. Not Playable means shown on the select screen as coming soon.</summary>
    public sealed record ClassInfo(string Id, string Name, string Tagline, string Weapon, bool Playable);

    /// <summary>The contestants. No Godot dependency. Each playable one needs a tree in SkillTreeData.</summary>
    public static class ClassData
    {
        public const string DefaultId = "soldier";

        public static readonly IReadOnlyList<ClassInfo> All = new ClassInfo[]
        {
            new("soldier", "Soldier", "All-rounder with a rifle and a bag of gadgets", "Assault rifle", true),
            new("pyro", "Pyro", "Burns crowds up close and leaves the floor on fire", "Flamethrower", false),
            new("huntress", "Huntress", "Fast, fragile and deadly from across the arena", "Longbow", false),
            new("knight", "Knight", "Wades in behind a shield and holds the line", "Greatsword", false),
            new("mercenary", "Mercenary", "Gets paid double and spends it on bigger guns", "Twin SMGs", false)
        };

        public static ClassInfo Find(string id) => All.FirstOrDefault(c => c.Id == id);
    }
}
