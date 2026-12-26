using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>The bottom of a strange sea: coral, wrecks, giant clams and carved stones that glow.</summary>
    public static class CosmicScenery
    {
        private static readonly Color Coral = new("ff6f7a"), CoralOrange = new("ffa04a"), CoralPurple = new("b05ae8"), Rock = new("3f5f74"), RockDark = new("284354"), Rune = new("4affd8"), Wood = new("6f5a4a"),
            WoodDark = new("45382f"), Weed = new("3fae6a"), WeedDark = new("2a7a54"), Shell = new("f0d8e4"), Flesh = new("e86a9a"), Pearl = new("fdf6ff"), Gold = new("e8c04a"), Bone = new("e4ead8"), Iron = new("37454c");

        public static LowPoly.Block WallCap(int i) => (i % 3) switch
        {
            0 => Round(0, 0.16f, 0, 0.75f, 0.35f, 0.34f, CoralPurple, 0f, default, 7),
            1 => Round(0, 0.10f, 0, 0.80f, 0.55f, 0.22f, Coral, 0f, default, 6),
            _ => Taper(0, 0.26f, 0, new(0.26f, 0.16f), new(0.06f, 0.05f), 0.6f, Weed)
        };

        public static void Details(List<LowPoly.Block> blocks)
        {
            StageLook.Scatter(51, 210, (x, z, r) =>
            {
                float turn = r.NextSingle() * 3f, size = 0.45f + r.NextSingle() * 0.4f;
                bool road = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < ArenaLayout.RoadHalfWidth;
                if (road) // the paving of a drowned temple
                {
                    blocks.Add(Box(x, 0.010f, z, size, 0.02f, size, r.Next(2) == 0 ? new Color("3a6b7c") : new Color("264c5c"), 0f, new(0, Mathf.Round(turn) * 0.78f, 0)));
                    return;
                }
                switch (r.Next(5))
                {
                    case 0:
                        for (int i = 0; i < 5; i++) // starfish
                        {
                            float a = turn + i * Mathf.Tau / 5f;
                            blocks.Add(Taper(x + Mathf.Cos(a) * 0.13f, 0.04f, z + Mathf.Sin(a) * 0.13f, new(0.26f, 0.10f), new(0.18f, 0.06f), 0.06f, CoralOrange, 0f, new(0, -a, 0)));
                        }
                        break;
                    case 1: blocks.Add(Round(x, 0.05f, z, 0.24f, 0.10f, 0.10f, Shell, 0f, default, 6)); break;
                    case 2:
                        blocks.Add(Taper(x, 0.16f, z, new(0.10f, 0.05f), new(0.03f, 0.02f), 0.34f, Weed, 0f, new(0.15f, turn, 0.2f)));
                        blocks.Add(Taper(x + 0.12f, 0.12f, z, new(0.10f, 0.05f), new(0.03f, 0.02f), 0.26f, WeedDark, 0f, new(-0.2f, turn, -0.2f)));
                        break;
                    case 3: blocks.Add(Round(x, 0.06f, z, 0.12f, 0.05f, 0.12f, Rune, 0.9f, default, 5)); break;
                    default: blocks.Add(Box(x, 0.004f, z, 1.6f * size, 0.02f, 0.12f, new Color("3f8288"), 0f, new(0, turn, 0))); break; // sand ripple
                }
            });
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => index % 2 == 0 ? Rowboat() : WhaleBones(),
            PropKind.Container => Wreck(),
            PropKind.Dumpster => new() // giant clam with a pearl
            {
                Oval(0, 0.30f, 0, new(1.5f, 0.8f), new(2.2f, 1.2f), 0.6f, Shell, 0f, default, 9), Oval(0, 0.62f, 0.05f, new(1.9f, 0.95f), new(1.7f, 0.8f), 0.08f, Flesh, 0.1f, default, 9), Round(0.05f, 0.82f, 0.12f, 0.42f, 0.42f, 0.34f, Pearl, 0.6f),
                Oval(0, 1.05f, -0.42f, new(2.2f, 0.3f), new(1.3f, 0.2f), 0.72f, Shell.Darkened(0.06f), 0f, new(-0.3f, 0, 0), 9), Box(-0.5f, 1.05f, -0.28f, 0.08f, 0.6f, 0.1f, Flesh, 0f, new(-0.3f, 0, 0.2f)), Box(0.5f, 1.05f, -0.28f, 0.08f, 0.6f, 0.1f, Flesh, 0f, new(-0.3f, 0, -0.2f))
            },
            PropKind.Crates => new() // brain coral on a stack of rock
            {
                Round(0, 0.30f, 0, 1.5f, 1.25f, 0.6f, Rock, 0f, default, 7), Round(0, 0.75f, 0, 1.25f, 1.35f, 0.34f, CoralPurple), Round(0, 1.10f, 0, 1.35f, 0.95f, 0.36f, CoralPurple.Lightened(0.08f)), Round(0, 1.38f, 0, 0.95f, 0.4f, 0.20f, CoralPurple.Lightened(0.16f)),
                Round(0.5f, 0.62f, 0.45f, 0.3f, 0.44f, 0.36f, CoralOrange, 0f, default, 6), Round(0.5f, 0.82f, 0.45f, 0.30f, 0.30f, 0.05f, Rune, 0.6f, default, 6)
            },
            PropKind.LampPost => new() // the lure of something buried
            {
                Round(0, 0.14f, 0, 0.45f, 0.30f, 0.28f, RockDark), Round(0, 1.2f, 0, 0.22f, 0.15f, 2.1f, new Color("4a3a78"), 0f, new(0, 0, 0.05f)), Round(-0.02f, 2.7f, 0.12f, 0.15f, 0.10f, 1.1f, new Color("4a3a78"), 0f, new(0.3f, 0, 0)),
                Round(0, 3.22f, 0.34f, 0.2f, 0.5f, 0.22f, Rune, 1f), Round(0, 3.44f, 0.34f, 0.5f, 0.2f, 0.22f, Rune, 1f)
            },
            PropKind.Barrier => CoralRidge(index),
            PropKind.Sandbags => Anemones(),
            PropKind.Planter => new() // kelp growing out of a ring of old stones
            {
                Round(0, 0.24f, 0, 2.3f, 2.0f, 0.48f, Rock, 0f, default, 9), Round(0, 0.50f, 0, 1.6f, 1.5f, 0.10f, RockDark, 0f, default, 9), Box(0, 0.30f, 1.0f, 0.3f, 0.24f, 0.1f, Rune, 0.9f), Box(0.98f, 0.30f, 0, 0.1f, 0.24f, 0.3f, Rune, 0.9f), Box(-0.98f, 0.30f, 0, 0.1f, 0.24f, 0.3f, Rune, 0.9f),
                Taper(0, 1.7f, 0, new(0.34f, 0.12f), new(0.22f, 0.08f), 2.4f, Weed, 0f, new(0.08f, 0.4f, 0.10f)), Taper(0.4f, 1.4f, 0.2f, new(0.30f, 0.10f), new(0.12f, 0.06f), 1.9f, WeedDark, 0f, new(0.1f, 1.2f, -0.2f)),
                Taper(-0.4f, 1.5f, -0.15f, new(0.30f, 0.10f), new(0.12f, 0.06f), 2.0f, WeedDark, 0f, new(-0.15f, 2.2f, 0.15f)), Taper(0.1f, 1.2f, -0.45f, new(0.28f, 0.10f), new(0.10f, 0.06f), 1.5f, Weed, 0f, new(-0.25f, 0.2f, 0)),
                Taper(-0.15f, 2.7f, 0.1f, new(0.9f, 0.5f), new(0.3f, 0.2f), 0.6f, Weed.Lightened(0.08f), 0f, new(0.2f, 0.5f, 0.1f))
            },
            _ => new() // toppled idol
            {
                Oval(0, 0.10f, 0, new(2.2f, 1.8f), new(1.8f, 1.4f), 0.20f, RockDark), Box(-0.1f, 0.38f, 0, 1.5f, 0.5f, 0.7f, Rock, 0f, new(0.1f, 0.35f, 0.12f)), Box(-0.3f, 0.64f, 0.05f, 0.22f, 0.04f, 0.22f, Rune, 1f, new(0.1f, 0.35f, 0.12f)),
                Box(0.15f, 0.57f, -0.1f, 0.22f, 0.06f, 0.22f, Rune, 1f, new(0.1f, 0.35f, 0.12f)), Taper(0.85f, 0.25f, 0.45f, new(0.5f, 0.5f), new(0.3f, 0.3f), 0.4f, Rock, 0f, new(0.3f, 0.5f, 0)), Round(-0.75f, 0.32f, -0.5f, 0.2f, 0.4f, 0.4f, Coral, 0f, default, 6)
            }
        };

        private static List<LowPoly.Block> Rowboat()
        {
            var blocks = new List<LowPoly.Block>
            {
                Taper(0, 0.45f, 0.1f, new(1.1f, 3.4f), new(1.95f, 4.0f), 0.8f, Wood), Taper(0, 0.86f, 0.1f, new(1.6f, 3.6f), new(1.6f, 3.6f), 0.05f, WoodDark), Taper(0, 0.55f, -2.0f, new(0.3f, 0.3f), new(1.0f, 0.4f), 0.7f, Wood),
                Box(-0.92f, 0.92f, 0.1f, 0.14f, 0.14f, 4.0f, WoodDark), Box(0.92f, 0.92f, 0.1f, 0.14f, 0.14f, 4.0f, WoodDark), Box(0, 0.95f, -0.7f, 1.8f, 0.08f, 0.34f, Wood), Box(0, 0.95f, 0.9f, 1.8f, 0.08f, 0.34f, Wood),
                Round(0.2f, 1.1f, 0.1f, 0.75f, 0.45f, 0.5f, Coral, 0f, default, 7), Box(-0.4f, 1.12f, 0.2f, 0.1f, 0.08f, 2.6f, Wood.Lightened(0.15f), 0f, new(0.1f, 0.3f, 0)), Round(-0.35f, 1.0f, 1.55f, 0.5f, 0.3f, 0.3f, Gold, 0.15f, default, 7)
            };
            return blocks;
        }

        private static List<LowPoly.Block> WhaleBones()
        {
            var blocks = new List<LowPoly.Block>
            {
                Oval(0, 0.12f, 0, new(2.0f, 4.4f), new(1.6f, 3.9f), 0.24f, RockDark, 0f, default, 10), Box(0, 1.25f, 0.4f, 0.26f, 0.2f, 3.2f, Bone.Darkened(0.08f)), Taper(0, 0.62f, -1.65f, new(1.3f, 1.1f), new(0.9f, 0.9f), 0.8f, Bone),
                Box(-0.42f, 0.70f, -2.05f, 0.24f, 0.26f, 0.2f, RockDark), Box(0.42f, 0.70f, -2.05f, 0.24f, 0.26f, 0.2f, RockDark), Box(0, 0.7f, 0.4f, 0.9f, 0.8f, 2.4f, RockDark)
            };
            for (int i = 0; i < 5; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float z = -0.9f + 0.62f * i;
                    blocks.Add(Box(side * 0.45f, 1.18f, z, 0.75f, 0.14f, 0.18f, Bone, 0f, new(0, 0, -0.30f * side)));
                    blocks.Add(Taper(side * 0.84f, 0.62f, z, new(0.10f, 0.14f), new(0.14f, 0.18f), 1.0f, Bone, 0f, new(0, 0, 0.08f * side)));
                }
            }
            return blocks;
        }

        private static List<LowPoly.Block> Wreck()
        {
            var blocks = new List<LowPoly.Block>
            {
                Taper(0, 0.75f, 0, new(1.6f, 5.2f), new(2.6f, 6f), 1.5f, Wood), Box(0, 1.54f, 0, 2.5f, 0.12f, 5.9f, WoodDark), Box(0, 1.85f, 2.2f, 2.5f, 0.6f, 1.5f, Wood), Box(0, 2.18f, 2.2f, 2.6f, 0.10f, 1.6f, WoodDark),
                Box(-1.2f, 1.75f, -0.8f, 0.12f, 0.36f, 4.2f, WoodDark), Box(1.2f, 1.75f, -0.8f, 0.12f, 0.36f, 4.2f, WoodDark), Round(0, 1.95f, -0.6f, 0.34f, 0.26f, 0.7f, Wood.Lightened(0.1f)), Box(0.1f, 1.68f, -1.7f, 1.2f, 0.10f, 1.0f, Iron),
                Round(-0.6f, 1.78f, 0.7f, 0.8f, 0.5f, 0.4f, Coral, 0f, default, 7), Round(0.7f, 1.74f, 0.4f, 0.5f, 0.7f, 0.34f, CoralOrange, 0f, default, 6)
            };
            for (int i = 0; i < 4; i++) blocks.Add(Box(0, 0.95f, -2.1f + 1.3f * i, 2.42f, 0.34f, 0.34f, Rune, 0.7f)); // light in the gun ports
            return blocks;
        }

        private static List<LowPoly.Block> CoralRidge(int index)
        {
            Color[] colors = { Coral, CoralOrange, CoralPurple };
            var blocks = new List<LowPoly.Block> { Taper(0, 0.14f, 0, new(2.6f, 0.6f), new(2.3f, 0.45f), 0.28f, Rock) };
            for (int i = 0; i < 6; i++)
            {
                float x = -1.08f + 0.43f * i;
                blocks.Add(Round(x, 0.46f, 0.05f * (i % 2 * 2 - 1), 0.20f, 0.40f, 0.44f, colors[(i + index) % 3], 0f, new(0, 0, 0.15f * Mathf.Sin(i * 2f)), 6));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Anemones()
        {
            var blocks = new List<LowPoly.Block> { Taper(0, 0.10f, 0, new(2.8f, 0.8f), new(2.6f, 0.6f), 0.20f, RockDark) };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.05f + 0.7f * i;
                Color color = i % 2 == 0 ? CoralPurple : Coral;
                blocks.Add(Round(x, 0.32f, 0, 0.42f, 0.58f, 0.30f, color));
                for (int t = 0; t < 5; t++)
                {
                    float a = t * Mathf.Tau / 5f + i;
                    blocks.Add(Taper(x + Mathf.Cos(a) * 0.18f, 0.56f, Mathf.Sin(a) * 0.18f, new(0.10f, 0.10f), new(0.04f, 0.04f), 0.26f, color.Lightened(0.35f), 0.2f, new(Mathf.Sin(a) * 0.4f, 0, -Mathf.Cos(a) * 0.4f)));
                }
            }
            return blocks;
        }
    }
}
