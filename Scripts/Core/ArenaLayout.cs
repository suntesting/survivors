using System.Collections.Generic;

namespace Survivors
{
    public enum PropKind
    {
        Car,
        Container,
        Dumpster,
        Crates,
        LampPost,
        Barrier,
        Sandbags,
        Planter,
        Rubble
    }

    /// <summary>One solid object, centred at (X, Z). Turned means rotated a quarter turn.</summary>
    public readonly record struct Prop(PropKind Kind, float X, float Z, bool Turned = false)
    {
        public float Height => ArenaLayout.SizeOf(Kind).Height;
        public float SizeX => Turned ? ArenaLayout.SizeOf(Kind).Depth : ArenaLayout.SizeOf(Kind).Width;
        public float SizeZ => Turned ? ArenaLayout.SizeOf(Kind).Width : ArenaLayout.SizeOf(Kind).Depth;
    }

    /// <summary>
    /// Where everything stands in the city-block arena: a crossroads with four
    /// corner lots. Low props (under <see cref="ShotHeight"/>) stop zombies but can
    /// be fired over; tall ones also stop shots. Plain data with no Godot
    /// dependency, checked by Tests/ArenaLayoutTests.cs.
    /// </summary>
    public static class ArenaLayout
    {
        public const float HalfSize = 24f;
        public const float RoadHalfWidth = 4f;

        /// <summary>Height that bullets fly at.</summary>
        public const float ShotHeight = 0.9f;

        /// <summary>Clearance kept around props when finding paths: a little over a walker's radius, or a brute's with room for the grid.</summary>
        public const float WalkMargin = 0.45f, WideWalkMargin = 0.95f;

        /// <summary>
        /// The show's entrances: a point just inside the middle of each wall, where new
        /// enemies come in, and how far to each side of it along the wall they may spread.
        /// </summary>
        public static readonly IReadOnlyList<(float X, float Z)> Gates = new[]
        {
            (0f, -HalfSize + GateInset), (HalfSize - GateInset, 0f), (0f, HalfSize - GateInset), (-HalfSize + GateInset, 0f)
        };
        public const float GateSpread = 3.2f, GateInset = 1.4f;

        public static readonly IReadOnlyList<Prop> Props = new Prop[]
        {
            // Crossroads: a lamp on each corner, with wrecks and roadblocks further out.
            new(PropKind.LampPost, -5f, -5f), new(PropKind.LampPost, 5f, -5f),
            new(PropKind.LampPost, -5f, 5f), new(PropKind.LampPost, 5f, 5f),
            new(PropKind.Car, 1.6f, -14f), new(PropKind.Car, -15f, 1.4f, true),
            new(PropKind.Car, 17f, -1.6f, true), new(PropKind.Barrier, -1.8f, 11f),
            new(PropKind.Barrier, 1.8f, 12.5f), new(PropKind.Barrier, -2.2f, -9.5f),
            new(PropKind.Barrier, 10f, 1.8f, true), new(PropKind.Barrier, -9.5f, -2f, true),
            new(PropKind.Rubble, 1.5f, 20f),

            // North-east: loading yard.
            new(PropKind.Container, 13f, -16f, true), new(PropKind.Container, 19.5f, -10f),
            new(PropKind.Crates, 9f, -9f), new(PropKind.Crates, 10.6f, -9.4f),
            new(PropKind.Crates, 8f, -20f), new(PropKind.Sandbags, 13.5f, -7.5f),

            // North-west: small park.
            new(PropKind.Planter, -10f, -10f), new(PropKind.Planter, -17f, -10f),
            new(PropKind.Planter, -10f, -17f), new(PropKind.Planter, -17f, -17f),
            new(PropKind.Rubble, -21f, -21f), new(PropKind.Sandbags, -13.5f, -7f),

            // South-west: back alley.
            new(PropKind.Dumpster, -9f, 9f), new(PropKind.Dumpster, -20f, 12f, true),
            new(PropKind.Crates, -15f, 16f), new(PropKind.Rubble, -10f, 19f),
            new(PropKind.Sandbags, -14f, 8f), new(PropKind.Crates, -20.5f, 19.5f),

            // South-east: car park.
            new(PropKind.Car, 9f, 11f), new(PropKind.Car, 13f, 11.6f),
            new(PropKind.Car, 19f, 18f, true), new(PropKind.Dumpster, 20f, 7f),
            new(PropKind.Sandbags, 9f, 19f), new(PropKind.Barrier, 14f, 19.5f, true)
        };

        public static (float Width, float Height, float Depth) SizeOf(PropKind kind) => kind switch
        {
            PropKind.Car => (2.0f, 1.4f, 4.4f),
            PropKind.Container => (2.6f, 2.2f, 6.0f),
            PropKind.Dumpster => (2.2f, 1.4f, 1.2f),
            PropKind.Crates => (1.4f, 1.5f, 1.4f),
            PropKind.LampPost => (0.4f, 3.6f, 0.4f),
            PropKind.Barrier => (2.6f, 0.7f, 0.6f),
            PropKind.Sandbags => (2.8f, 0.7f, 0.8f),
            PropKind.Planter => (2.2f, 0.6f, 2.2f),
            _ => (2.2f, 0.65f, 1.8f) // Rubble
        };

        public static FlowField BuildFlowField(float margin = WalkMargin)
        {
            var field = new FlowField(HalfSize);
            // The surrounding wall: keep walkers a body's width inside it.
            float edge = HalfSize - margin;
            field.Block(-HalfSize, -HalfSize, HalfSize, -edge, 0f);
            field.Block(-HalfSize, edge, HalfSize, HalfSize, 0f);
            field.Block(-HalfSize, -HalfSize, -edge, HalfSize, 0f);
            field.Block(edge, -HalfSize, HalfSize, HalfSize, 0f);
            foreach (var prop in Props)
            {
                field.Block(prop.X - prop.SizeX / 2f, prop.Z - prop.SizeZ / 2f,
                    prop.X + prop.SizeX / 2f, prop.Z + prop.SizeZ / 2f, margin);
            }
            return field;
        }
    }
}
