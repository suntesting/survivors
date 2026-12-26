using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>A factory floor: presses, furnaces, conveyor belts, vats and scrap.</summary>
    public static class RobotScenery
    {
        private static readonly Color Steel = new("a3abb2"), SteelDark = new("565d64"), Black = new("24262a"), Yellow = new("f2b51f"), Hot = new("ff7a1f"),
            Rust = new("9a5530"), Red = new("c93a2a"), Teal = new("3f8a8a"), Copper = new("c67a44"), Belt = new("2e3136"), Lamp = new("ff5a2a"), Screen = new("5ff2ff");

        public static LowPoly.Block WallCap(int i) => Box(0, 0.10f, 0, 0.84f, 0.20f, 0.72f, i % 2 == 0 ? Yellow : Black);

        public static void Details(List<LowPoly.Block> blocks)
        {
            // Floor plates in the four halls, and chevrons moving traffic along the belts.
            for (int i = 0; i < 100; i++)
            {
                int column = i % 10, row = i / 10;
                // Five each side of the roads, from just past the kerb.
                float x = column < 5 ? -7.2f - 4f * column : 7.2f + 4f * (column - 5), z = row < 5 ? -7.2f - 4f * row : 7.2f + 4f * (row - 5);
                blocks.Add(Box(x, -0.045f, z, 3.8f, 0.1f, 3.8f, (column + row) % 2 == 0 ? new Color("5f666d") : new Color("545a60")));
            }
            for (float d = 6f; d < 22f; d += 1.6f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    foreach (int half in new[] { -1, 1 })
                    {
                        Color color = Yellow.Darkened(0.25f);
                        blocks.Add(Box(half * 0.45f, 0.007f, d * side, 1.0f, 0.02f, 0.18f, color, 0f, new(0, half * side * 0.6f, 0)));
                        blocks.Add(Box(d * side, 0.007f, half * 0.45f, 0.18f, 0.02f, 1.0f, color, 0f, new(0, -half * side * 0.6f, 0)));
                    }
                }
            }
            StageLook.Scatter(21, 90, (x, z, r) =>
            {
                float turn = r.NextSingle() * 3f;
                switch (r.Next(4))
                {
                    case 0: blocks.Add(Round(x, 0.04f, z, 0.26f, 0.26f, 0.05f, Copper, 0f, default, 6)); break;
                    case 1: blocks.Add(Box(x, 0.03f, z, 0.4f, 0.05f, 0.10f, Steel, 0f, new(0, turn, 0))); break;
                    case 2: blocks.Add(Round(x, 0.008f, z, 0.9f + r.NextSingle(), 0.8f, 0.02f, new Color("2a2622"), 0f, default, 10)); break; // oil
                    default: blocks.Add(Box(x, 0.03f, z, 0.16f, 0.05f, 0.16f, Rust, 0f, new(0, turn, 0))); break;
                }
            }, onRoads: false);
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => Press(index),
            PropKind.Container => Furnace(),
            PropKind.Dumpster => new() // skip full of robot parts
            {
                Taper(0, 0.50f, 0, new(1.8f, 0.9f), new(2.2f, 1.2f), 0.9f, Teal), Box(0, 0.92f, 0, 2.2f, 0.10f, 1.2f, Black), Box(-0.6f, 1.12f, 0.1f, 0.5f, 0.4f, 0.45f, Steel, 0f, new(0.3f, 0.4f, 0.2f)),
                Box(-0.6f, 1.14f, -0.14f, 0.3f, 0.2f, 0.1f, Screen, 0.6f, new(0.3f, 0.4f, 0.2f)), Round(0.2f, 1.08f, -0.1f, 0.7f, 0.7f, 0.12f, Copper, 0f, new(0.4f, 0, 0.3f)),
                Box(0.65f, 1.12f, 0.15f, 0.2f, 0.7f, 0.2f, Red, 0f, new(0.7f, 0, 0.8f)), Box(0.1f, 1.02f, 0.25f, 0.8f, 0.16f, 0.2f, Rust, 0f, new(0, 0.6f, 0.2f))
            },
            PropKind.Crates => new() // stacked parts boxes
            {
                Box(0, 0.42f, 0, 1.4f, 0.84f, 1.4f, SteelDark), Box(0, 0.42f, 0, 1.43f, 0.24f, 1.43f, Yellow), Box(0, 0.86f, 0, 1.3f, 0.06f, 1.3f, Black),
                Box(0.12f, 1.16f, -0.08f, 0.95f, 0.58f, 0.95f, index % 2 == 0 ? Red : Teal), Box(0.12f, 1.47f, -0.08f, 0.8f, 0.06f, 0.8f, Black), Box(0.12f, 1.2f, -0.57f, 0.4f, 0.2f, 0.03f, Lamp, 0.8f)
            },
            PropKind.LampPost => new() // warning beacon
            {
                Box(0, 0.12f, 0, 0.4f, 0.24f, 0.4f, Yellow), Taper(0, 1.7f, 0, new(0.16f, 0.16f), new(0.12f, 0.12f), 3.0f, SteelDark), Box(0, 1.0f, 0, 0.18f, 0.3f, 0.18f, Yellow), Box(0, 1.6f, 0, 0.17f, 0.3f, 0.17f, Yellow),
                Round(0, 3.2f, 0, 0.42f, 0.42f, 0.10f, Black), Round(0, 3.40f, 0, 0.36f, 0.24f, 0.32f, Hot, 1f), Round(0, 3.58f, 0, 0.42f, 0.30f, 0.06f, Black)
            },
            PropKind.Barrier => HazardBarrier(),
            PropKind.Sandbags => Conveyor(),
            PropKind.Planter => new() // vat of molten metal under a pipe
            {
                Round(0, 0.28f, 0, 2.0f, 2.2f, 0.56f, SteelDark, 0f, default, 12), Round(0, 0.40f, 0, 2.24f, 2.24f, 0.12f, Yellow, 0f, default, 12), Round(0, 0.58f, 0, 1.9f, 1.9f, 0.05f, Hot, 0.9f, default, 12),
                Round(0.3f, 0.61f, 0.2f, 0.7f, 0.6f, 0.03f, new Color("ffd27a"), 1f), Round(0, 1.75f, 0, 0.18f, 0.24f, 2.3f, new Color("ffb04a"), 0.9f), Round(0, 2.95f, 0, 0.34f, 0.6f, 0.4f, SteelDark),
                Round(0, 3.1f, 0.6f, 0.3f, 0.3f, 1.2f, Steel, 0f, AlongZ), Round(0, 1.9f, 1.02f, 0.26f, 0.26f, 2.6f, Steel)
            },
            _ => new() // scrap heap
            {
                Taper(-0.1f, 0.18f, 0, new(2.1f, 1.7f), new(1.2f, 0.9f), 0.36f, Rust), Round(0.5f, 0.42f, -0.2f, 0.8f, 0.8f, 0.12f, Steel, 0f, new(0.5f, 0, 0.3f)), Round(0.5f, 0.42f, -0.2f, 0.3f, 0.3f, 0.16f, Black, 0f, new(0.5f, 0, 0.3f)),
                Box(-0.5f, 0.42f, 0.2f, 0.5f, 0.4f, 0.4f, Teal, 0f, new(0.3f, 0.5f, 0.3f)), Box(-0.44f, 0.46f, 0.42f, 0.24f, 0.14f, 0.1f, Screen, 0.4f, new(0.3f, 0.5f, 0.3f)),
                Box(0.1f, 0.46f, 0.35f, 1.1f, 0.12f, 0.14f, Copper, 0f, new(0, -0.5f, 0.25f)), Box(-0.8f, 0.2f, -0.5f, 0.4f, 0.3f, 0.4f, SteelDark, 0f, new(0.2f, 0.8f, 0))
            }
        };

        private static List<LowPoly.Block> Press(int index)
        {
            Color paint = index % 2 == 0 ? Red : Teal;
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 0.25f, 0, 2.0f, 0.5f, 4.4f, SteelDark), Box(0, 0.53f, 0, 1.5f, 0.08f, 4.2f, Belt), Box(0, 0.95f, 0, 2.0f, 0.86f, 1.5f, paint), Box(0, 1.37f, 0, 1.7f, 0.06f, 1.2f, Black),
                Box(0, 0.75f, -0.78f, 1.3f, 0.36f, 0.05f, Hot, 0.8f), Box(0, 0.75f, 0.78f, 1.3f, 0.36f, 0.05f, Hot, 0.8f),
                Round(-0.5f, 1.38f, 0, 0.36f, 0.30f, 0.12f, Steel), Round(0.5f, 1.38f, 0, 0.36f, 0.30f, 0.12f, Steel), Box(0.95f, 1.1f, 0.4f, 0.14f, 0.3f, 0.4f, Screen, 0.7f),
                Box(0, 0.74f, -1.7f, 0.5f, 0.34f, 0.5f, Steel), Box(0, 0.68f, 1.6f, 0.7f, 0.22f, 0.7f, Copper)
            };
            for (float z = -2f; z <= 2f; z += 1f)
            {
                foreach (float x in new[] { -0.88f, 0.88f }) blocks.Add(Box(x, 0.53f, z, 0.2f, 0.1f, 0.5f, Yellow));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Furnace()
        {
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 1.0f, 0, 2.4f, 2.0f, 5.8f, SteelDark), Box(0, 2.02f, 0, 2.6f, 0.14f, 6f, Black), Box(0, 0.12f, 0, 2.6f, 0.24f, 6f, Yellow),
                Round(-0.5f, 2.15f, -1.8f, 0.8f, 0.7f, 0.14f, Steel), Round(-0.5f, 2.23f, -1.8f, 0.5f, 0.5f, 0.05f, Hot, 1f), Round(0.4f, 2.15f, 1.6f, 0.9f, 0.8f, 0.14f, Steel), Round(0.4f, 2.23f, 1.6f, 0.55f, 0.55f, 0.05f, Hot, 1f),
                Box(0.5f, 2.13f, -0.4f, 0.8f, 0.10f, 1.2f, Red)
            };
            for (int i = 0; i < 4; i++)
            {
                float z = -2.1f + 1.4f * i;
                blocks.Add(Box(0, 0.95f, z, 2.46f, 0.7f, 0.8f, Hot, 0.8f)); // glowing hatches on both sides
                blocks.Add(Box(0, 0.95f, z, 2.52f, 0.08f, 0.9f, Black));
                blocks.Add(Box(0, 1.0f, z + 0.7f, 2.56f, 1.8f, 0.16f, Steel));
            }
            return blocks;
        }

        private static List<LowPoly.Block> HazardBarrier()
        {
            var blocks = new List<LowPoly.Block> { Box(0, 0.40f, 0, 2.6f, 0.44f, 0.24f, Yellow), Box(-1f, 0.12f, 0, 0.24f, 0.24f, 0.6f, Black), Box(1f, 0.12f, 0, 0.24f, 0.24f, 0.6f, Black) };
            for (int i = 0; i < 4; i++) blocks.Add(Box(-0.96f + 0.64f * i, 0.40f, 0, 0.26f, 0.45f, 0.26f, Black));
            foreach (float x in new[] { -1.1f, 1.1f }) blocks.Add(Round(x, 0.68f, 0, 0.2f, 0.14f, 0.12f, Lamp, 1f));
            return blocks;
        }

        private static List<LowPoly.Block> Conveyor()
        {
            var blocks = new List<LowPoly.Block> { Box(0, 0.42f, 0, 2.7f, 0.10f, 0.6f, Belt), Box(0, 0.38f, 0.36f, 2.8f, 0.16f, 0.08f, Yellow), Box(0, 0.38f, -0.36f, 2.8f, 0.16f, 0.08f, Yellow) };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.05f + 0.7f * i;
                blocks.Add(Box(x, 0.16f, 0, 0.12f, 0.32f, 0.7f, SteelDark));
                blocks.Add(Box(x, 0.475f, 0, 0.06f, 0.02f, 0.6f, Steel));
            }
            blocks.Add(Box(-0.75f, 0.58f, 0, 0.32f, 0.22f, 0.3f, Red));
            blocks.Add(Round(0.05f, 0.56f, 0, 0.36f, 0.36f, 0.16f, Copper));
            blocks.Add(Box(0.85f, 0.59f, 0, 0.3f, 0.24f, 0.34f, Teal));
            return blocks;
        }
    }
}
