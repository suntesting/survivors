using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>The dead city: wrecked cars, containers, dumpsters and roadblocks around a crossroads.</summary>
    public static class CityScenery
    {
        private static readonly Color Concrete = new("85837b"), ConcreteDark = new("5f5e59"), Marking = new("b9b08a"),
            Rust = new("7a4a30"), Tyre = new("1b1c1f"), Glass = new("20303a"), Wood = new("8a6540"), WoodDark = new("5e4429"),
            Sand = new("a08e62"), Metal = new("3a3f45"), Lamp = new("ffcf7a"), Bark = new("4a3a2c"), Leaf = new("5b6b34"),
            Steel = new("2f6b52"), SteelDark = new("234f3d"), Brick = new("5a3a33");
        private static readonly Color[] CarPaint = { new("8c3b32"), new("3f627d"), new("b0a58c"), new("5b6a4a") };

        // A broken, uneven top.
        public static LowPoly.Block WallCap(int i)
        {
            float height = 0.35f + 0.25f * Mathf.Sin(i * 2.7f);
            return Box(0, height / 2f, 0, 0.98f, height, 0.6f, i % 3 == 0 ? ConcreteDark : Concrete);
        }

        public static void Details(List<LowPoly.Block> blocks)
        {
            for (float d = 6.5f; d < ArenaLayout.HalfSize - 1f; d += 3f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    blocks.Add(Box(0, -0.038f, d * side, 0.18f, 0.1f, 1.5f, Marking));
                    blocks.Add(Box(d * side, -0.038f, 0, 1.5f, 0.1f, 0.18f, Marking));
                }
            }
            // Parking bays in the south-east lot.
            for (float x = 7f; x <= 15f; x += 4f) blocks.Add(Box(x, -0.046f, 11.3f, 0.12f, 0.1f, 5f, Marking));
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => Car(CarPaint[index % CarPaint.Length]),
            PropKind.Container => Container(),
            PropKind.Dumpster => new()
            {
                Taper(0, 0.65f, 0, new(1.9f, 1.0f), new(2.15f, 1.15f), 1.0f, SteelDark),
                Box(0, 1.22f, 0.02f, 2.2f, 0.12f, 1.2f, Steel),
                Box(-0.55f, 1.32f, 0.1f, 0.9f, 0.1f, 0.9f, Metal),
                Box(-0.8f, 0.08f, 0, 0.2f, 0.16f, 0.8f, Tyre), Box(0.8f, 0.08f, 0, 0.2f, 0.16f, 0.8f, Tyre)
            },
            PropKind.Crates => new()
            {
                Box(0, 0.45f, 0, 1.4f, 0.9f, 1.4f, Wood),
                Box(0, 0.2f, 0, 1.44f, 0.12f, 1.44f, WoodDark), Box(0, 0.72f, 0, 1.44f, 0.12f, 1.44f, WoodDark),
                Box(-0.15f, 1.2f, 0.1f, 0.85f, 0.6f, 0.85f, Wood), Box(-0.15f, 1.46f, 0.1f, 0.89f, 0.08f, 0.89f, WoodDark)
            },
            PropKind.LampPost => new()
            {
                Taper(0, 0.15f, 0, new(0.4f, 0.4f), new(0.26f, 0.26f), 0.3f, ConcreteDark),
                Taper(0, 1.8f, 0, new(0.14f, 0.14f), new(0.09f, 0.09f), 3.2f, Metal),
                Taper(0, 3.45f, 0, new(0.5f, 0.5f), new(0.3f, 0.3f), 0.2f, Metal),
                Box(0, 3.32f, 0, 0.36f, 0.08f, 0.36f, Lamp, 1f)
            },
            PropKind.Barrier => new()
            {
                Taper(0, 0.12f, 0, new(2.6f, 0.6f), new(2.6f, 0.55f), 0.24f, Concrete),
                Taper(0, 0.46f, 0, new(2.6f, 0.42f), new(2.6f, 0.22f), 0.46f, Concrete),
                Box(-0.7f, 0.5f, 0, 0.35f, 0.18f, 0.40f, Rust), Box(0.7f, 0.5f, 0, 0.35f, 0.18f, 0.40f, Rust)
            },
            PropKind.Sandbags => Sandbags(),
            PropKind.Planter => new()
            {
                Taper(0, 0.28f, 0, new(2.0f, 2.0f), new(2.2f, 2.2f), 0.56f, Concrete),
                Box(0, 0.57f, 0, 1.9f, 0.06f, 1.9f, Bark),
                Taper(0, 1.3f, 0, new(0.26f, 0.26f), new(0.14f, 0.14f), 1.5f, Bark),
                Taper(0.05f, 2.1f, 0, new(1.5f, 1.4f), new(0.9f, 1.0f), 0.7f, Leaf),
                Taper(-0.1f, 2.7f, 0.05f, new(1.0f, 1.0f), new(0.3f, 0.3f), 0.6f, Leaf.Lightened(0.08f))
            },
            _ => new() // Rubble
            {
                Taper(-0.3f, 0.2f, 0.1f, new(1.6f, 1.6f), new(0.9f, 1.0f), 0.4f, ConcreteDark),
                Taper(0.6f, 0.17f, -0.35f, new(0.9f, 0.9f), new(0.5f, 0.6f), 0.34f, Brick),
                Taper(-0.1f, 0.5f, 0, new(0.7f, 0.6f), new(0.4f, 0.3f), 0.3f, Concrete),
                Taper(0.7f, 0.14f, 0.5f, new(0.6f, 0.6f), new(0.35f, 0.3f), 0.28f, Concrete)
            }
        };

        private static List<LowPoly.Block> Car(Color paint)
        {
            var blocks = new List<LowPoly.Block>
            {
                Taper(0, 0.55f, 0, new(1.95f, 4.3f), new(1.85f, 4.1f), 0.5f, paint),
                Taper(0, 1.05f, 0.25f, new(1.7f, 2.4f), new(1.35f, 1.6f), 0.5f, Glass),
                Box(0, 1.32f, 0.25f, 1.38f, 0.08f, 1.65f, paint),
                Box(0, 0.82f, -1.45f, 1.0f, 0.03f, 0.8f, Rust), // burnt bonnet
                Box(0, 0.42f, -2.12f, 1.8f, 0.2f, 0.12f, Metal), Box(0, 0.42f, 2.12f, 1.8f, 0.2f, 0.12f, Metal)
            };
            foreach (float x in new[] { -0.86f, 0.86f })
            {
                foreach (float z in new[] { -1.35f, 1.35f }) blocks.Add(Taper(x, 0.3f, z, new(0.26f, 0.45f), new(0.26f, 0.45f), 0.6f, Tyre));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Container()
        {
            var blocks = new List<LowPoly.Block> { Box(0, 1.1f, 0, 2.5f, 2.16f, 5.9f, Steel) };
            for (float z = -2.6f; z <= 2.61f; z += 0.65f) blocks.Add(Box(0, 1.1f, z, 2.6f, 2.0f, 0.16f, SteelDark));
            blocks.Add(Box(0, 2.18f, 0, 2.6f, 0.06f, 6f, SteelDark));
            blocks.Add(Box(0.5f, 2.22f, 1.4f, 1.1f, 0.03f, 1.6f, Rust));
            return blocks;
        }

        private static List<LowPoly.Block> Sandbags()
        {
            var blocks = new List<LowPoly.Block>();
            for (int row = 0; row < 3; row++)
            {
                int count = 4 - row % 2;
                for (int i = 0; i < count; i++)
                {
                    float x = (i - (count - 1) / 2f) * 0.68f;
                    blocks.Add(Taper(x, 0.12f + row * 0.22f, 0, new(0.66f, 0.7f - row * 0.1f), new(0.54f, 0.5f - row * 0.1f), 0.23f, i % 2 == 0 ? Sand : Sand.Darkened(0.12f)));
                }
            }
            return blocks;
        }

    }
}
