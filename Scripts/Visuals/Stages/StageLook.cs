using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// How a stage looks: light, ground and wall colours, its two neon colours, and
    /// functions that build its props and ground details. A prop must fill the
    /// footprint and height in ArenaLayout.SizeOf, since every stage shares its collision.
    /// </summary>
    public sealed record StageLook(
        Color Sun, float SunEnergy, Color Ambient, float AmbientEnergy,
        Color Road, Color Kerb, Color NorthEast, Color NorthWest, Color SouthWest, Color SouthEast,
        Color Wall, Color WallDark, Color LampGlow, Color NeonA, Color NeonB,
        Func<PropKind, int, List<LowPoly.Block>> Prop,
        Action<List<LowPoly.Block>> Details,
        Func<int, LowPoly.Block> WallCap)
    {
        public static StageLook Of(StageId stage) => stage switch
        {
            StageId.Nightfall => new(
                new("b4c0ff"), 1.15f, new("8478b8"), 0.95f,
                new("4a4658"), new("5f5a70"), new("46584a"), new("425a48"), new("4a4460"), new("46584e"),
                new("57506a"), new("3a3548"), new("b06aff"), new("ff2f6a"), new("9a5cff"),
                NightfallScenery.Prop, NightfallScenery.Details, NightfallScenery.WallCap),
            StageId.Robots => new(
                new("ffd9b0"), 1.05f, new("8fa3b0"), 0.6f,
                new("33373c"), new("c79a22"), new("5a6066"), new("6b5a4c"), new("4f565e"), new("63594f"),
                new("6f767d"), new("43484e"), new("ff8a2e"), new("ffb01f"), new("ff4a1f"),
                RobotScenery.Prop, RobotScenery.Details, RobotScenery.WallCap),
            StageId.Fantasy => new(
                new("fff2c4"), 1.2f, new("b8d4f0"), 0.7f,
                new("d9b36a"), new("b98f4c"), new("6fbf4f"), new("5fb35a"), new("7cc655"), new("66b84a"),
                new("a9a4b8"), new("7d788f"), new("ff9ae0"), new("ff5ac8"), new("4fd8ff"),
                FantasyScenery.Prop, FantasyScenery.Details, FantasyScenery.WallCap),
            StageId.Aliens => new(
                new("d8ffe6"), 1.0f, new("8f9ac0"), 0.65f,
                new("4b4a50"), new("8a7658"), new("b8925c"), new("c29a62"), new("ad8854"), new("b58e5a"),
                new("6f7884"), new("4a525e"), new("6affc0"), new("5aff6a"), new("ff4ae0"),
                AlienScenery.Prop, AlienScenery.Details, AlienScenery.WallCap),
            StageId.Cosmic => new(
                new("a8f0ff"), 0.95f, new("4f86b8"), 0.85f,
                new("2f5a6b"), new("3f7480"), new("2a6a72"), new("256070"), new("30747a"), new("2b5f78"),
                new("4a7a86"), new("2f5260"), new("4affe0"), new("2fe8ff"), new("c05aff"),
                CosmicScenery.Prop, CosmicScenery.Details, CosmicScenery.WallCap),
            _ => new(
                new("ffe9c9"), 1.1f, new("9fb4cc"), 0.55f,
                new("35383d"), new("66655f"), new("5f5e59"), new("4d5a38"), new("66655f"), new("44474b"),
                new("85837b"), new("5f5e59"), new("ffcf7a"), new("ff3b4a"), new("ffd23a"),
                CityScenery.Prop, CityScenery.Details, CityScenery.WallCap)
        };

        /// <summary>Repeatable random spots in the arena, clear of the props and far enough apart that flat details don't flicker.</summary>
        public static void Scatter(int seed, int count, Action<float, float, Random> place, bool onRoads = true)
        {
            var random = new Random(seed);
            var taken = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                float x = (random.NextSingle() * 2f - 1f) * (ArenaLayout.HalfSize - 1f), z = (random.NextSingle() * 2f - 1f) * (ArenaLayout.HalfSize - 1f);
                bool road = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < ArenaLayout.RoadHalfWidth + 1.7f;
                bool blocked = false;
                foreach (var prop in ArenaLayout.Props)
                {
                    blocked |= Mathf.Abs(x - prop.X) < prop.SizeX / 2f + 0.5f && Mathf.Abs(z - prop.Z) < prop.SizeZ / 2f + 0.5f;
                }
                if (blocked || road && !onRoads || taken.Exists(t => t.DistanceTo(new Vector2(x, z)) < 1.25f)) continue;
                taken.Add(new Vector2(x, z));
                place(x, z, random);
            }
        }
    }
}
