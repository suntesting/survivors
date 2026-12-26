using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>A secret desert base after a very bad day: crashed saucers, bunkers, radar and glowing craters.</summary>
    public static class AlienScenery
    {
        private static readonly Color Hull = new("aeb9c8"), HullDark = new("5f6b80"), Glow = new("5aff8a"), Pink = new("ff5ae0"), Glass = new("6fe0ff"), Olive = new("6f7448"), OliveDark = new("4a4e30"),
            Sand = new("d0ab72"), SandDark = new("9a7a4c"), Concrete = new("9a9d9f"), ConcreteDark = new("6a6d70"), Red = new("d8402c"), White = new("eceff0"), Black = new("23262a"), Cactus = new("5a9a4a"), Rock = new("7a5a44");

        public static LowPoly.Block WallCap(int i) => i % 2 == 0
            ? Round(0, 0.12f, 0, 0.26f, 0.18f, 0.24f, Glow, 0.9f)
            : Box(0, 0.05f, 0, 0.84f, 0.10f, 0.74f, HullDark);

        public static void Details(List<LowPoly.Block> blocks)
        {
            for (float d = 6.5f; d < ArenaLayout.HalfSize - 1f; d += 3f) // runway lines and lights
            {
                foreach (int side in new[] { -1, 1 })
                {
                    blocks.Add(Box(0, 0.007f, d * side, 0.4f, 0.02f, 1.6f, White.Darkened(0.2f)));
                    blocks.Add(Box(d * side, 0.007f, 0, 1.6f, 0.02f, 0.4f, White.Darkened(0.2f)));
                    foreach (float edge in new[] { -4.4f, 4.4f })
                    {
                        blocks.Add(Round(edge, 0.05f, d * side, 0.24f, 0.14f, 0.10f, Glow, 1f, default, 6));
                        blocks.Add(Round(d * side, 0.05f, edge, 0.24f, 0.14f, 0.10f, Glow, 1f, default, 6));
                    }
                }
            }
            CropCircle(blocks, -13.6f, -13.6f, 2.2f);
            CropCircle(blocks, 13.5f, 15.5f, 1.9f);
            StageLook.Scatter(41, 130, (x, z, r) =>
            {
                float turn = r.NextSingle() * 3f, size = 0.4f + r.NextSingle() * 0.3f;
                switch (r.Next(6))
                {
                    case 0: blocks.Add(Round(x, 0.10f, z, 0.30f, 0.12f, 0.20f, Rock, 0f, new(0, turn, 0), 5)); break;
                    case 1: blocks.Add(Round(x, 0.10f, z, 0.20f, 0.26f, 0.20f, Cactus, 0f, default, 6)); break;
                    default: blocks.Add(Oval(x, 0.004f, z, new(size * 1.8f, size), new(size * 1.7f, size * 0.9f), 0.02f, r.Next(2) == 0 ? new Color("c7a068") : new Color("a5814e"), 0f, new(0, turn, 0), 10)); break;
                }
            }, onRoads: false);
        }

        private static void CropCircle(List<LowPoly.Block> blocks, float x, float z, float radius)
        {
            Color burnt = new("7a5f38"), sand = new("c29a62");
            float top = 0.006f;
            for (float r = radius; r > 0.3f; r -= 0.5f, top += 0.0015f)
            {
                blocks.Add(Round(x, top, z, r * 2f, r * 2f, 0.02f, burnt, 0f, default, 20));
                top += 0.0015f;
                blocks.Add(Round(x, top, z, r * 2f - 0.5f, r * 2f - 0.5f, 0.02f, sand, 0f, default, 20));
            }
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => index % 2 == 0 ? CrashedSaucer() : Jeep(),
            PropKind.Container => Bunker(),
            PropKind.Dumpster => new() // specimen tank, still occupied
            {
                Box(0, 0.18f, 0, 2.2f, 0.36f, 1.2f, HullDark), Box(0, 0.80f, 0, 1.7f, 0.9f, 0.9f, Glow, 0.35f), Round(0.1f, 0.85f, 0.46f, 0.5f, 0.4f, 0.10f, new Color("1f5a34"), 0f, AlongZ), Box(0, 1.32f, 0, 2.2f, 0.14f, 1.2f, HullDark),
                Box(-0.98f, 0.8f, 0, 0.22f, 1.0f, 1.1f, Hull), Box(0.98f, 0.8f, 0, 0.22f, 1.0f, 1.1f, Hull), Round(-0.4f, 1.42f, 0.1f, 0.24f, 0.2f, 0.08f, Red, 1f), Box(0.4f, 1.41f, 0, 0.6f, 0.05f, 0.5f, Glow, 0.8f)
            },
            PropKind.Crates => new() // army supply crates with something glowing inside
            {
                Box(0, 0.42f, 0, 1.4f, 0.84f, 1.4f, Olive), Box(0, 0.42f, 0, 1.44f, 0.10f, 1.44f, OliveDark), Box(0, 0.86f, 0, 1.42f, 0.06f, 1.42f, OliveDark),
                Box(-0.1f, 1.18f, 0.08f, 0.95f, 0.56f, 0.95f, Olive.Lightened(0.08f)), Box(-0.1f, 1.18f, 0.08f, 0.98f, 0.06f, 0.98f, Glow, 0.9f), Box(-0.1f, 1.48f, 0.08f, 0.5f, 0.05f, 0.5f, White)
            },
            PropKind.LampPost => new() // radar dish on a mast
            {
                Box(0, 0.12f, 0, 0.4f, 0.24f, 0.4f, ConcreteDark), Taper(0, 1.6f, 0, new(0.20f, 0.20f), new(0.10f, 0.10f), 2.9f, HullDark), Round(0, 3.2f, 0.12f, 0.25f, 1.1f, 0.26f, White, 0f, new(0.7f, 0, 0), 10),
                Round(0, 3.36f, 0.24f, 0.8f, 0.8f, 0.04f, Hull, 0f, new(0.7f, 0, 0), 10), Taper(0, 3.5f, 0.34f, new(0.06f, 0.06f), new(0.03f, 0.03f), 0.4f, Black, 0f, new(0.7f, 0, 0)), Round(0, 3.66f, 0.48f, 0.16f, 0.16f, 0.14f, Glow, 1f)
            },
            PropKind.Barrier => new() // striped roadblock
            {
                Taper(0, 0.14f, 0, new(2.6f, 0.6f), new(2.6f, 0.5f), 0.28f, Concrete), Taper(0, 0.48f, 0, new(2.6f, 0.36f), new(2.6f, 0.22f), 0.42f, White),
                Box(-0.95f, 0.48f, 0, 0.36f, 0.44f, 0.37f, Red), Box(0, 0.48f, 0, 0.36f, 0.44f, 0.37f, Red), Box(0.95f, 0.48f, 0, 0.36f, 0.44f, 0.37f, Red)
            },
            PropKind.Sandbags => Sandbags(),
            PropKind.Planter => new() // crater with a glowing alien plant
            {
                Round(0, 0.24f, 0, 2.3f, 1.7f, 0.48f, Rock, 0f, default, 9), Round(0, 0.50f, 0, 1.45f, 1.45f, 0.05f, Glow, 0.8f, default, 9), Round(0, 1.2f, 0, 0.30f, 0.16f, 1.4f, new Color("3f7a5a"), 0f, new(0.12f, 0, 0.1f), 6),
                Round(0.05f, 2.05f, -0.08f, 0.3f, 1.0f, 0.4f, new Color("7a3fa8")), Round(0.05f, 2.40f, -0.08f, 1.0f, 0.5f, 0.32f, Pink, 0.35f), Round(0.55f, 0.95f, 0.3f, 0.12f, 0.08f, 0.9f, new Color("3f7a5a"), 0f, new(0.3f, 0, -0.5f), 6),
                Round(0.78f, 1.45f, 0.42f, 0.4f, 0.2f, 0.3f, Pink, 0.4f), Round(-0.5f, 0.85f, 0.2f, 0.12f, 0.08f, 0.8f, new Color("3f7a5a"), 0f, new(0.2f, 0, 0.6f), 6), Round(-0.72f, 1.25f, 0.28f, 0.36f, 0.18f, 0.28f, Pink, 0.4f)
            },
            _ => new() // meteorite, still hot
            {
                Oval(0, 0.10f, 0, new(2.2f, 1.8f), new(1.7f, 1.3f), 0.20f, SandDark, 0f, default, 9), Oval(0, 0.38f, 0, new(1.3f, 1.1f), new(0.8f, 0.7f), 0.5f, Black, 0f, new(0.2f, 0.4f, 0.1f), 7),
                Box(0, 0.42f, 0.02f, 1.1f, 0.06f, 0.92f, Glow, 1f, new(0.35f, 0.3f, 0.3f)), Box(0.05f, 0.42f, 0, 0.07f, 0.44f, 1.0f, Glow, 1f, new(0.3f, 0.5f, 0.1f)), Round(0.8f, 0.2f, 0.45f, 0.4f, 0.2f, 0.26f, Black, 0f, default, 5)
            }
        };

        private static List<LowPoly.Block> CrashedSaucer()
        {
            // An oval ship with its nose dug into the sand.
            var blocks = new List<LowPoly.Block>
            {
                Oval(0, 0.12f, -1.5f, new(2.0f, 1.4f), new(1.4f, 0.8f), 0.24f, SandDark), Oval(0, 0.42f, 0, new(1.2f, 3.0f), new(2.0f, 4.3f), 0.34f, HullDark, 0f, new(0.06f, 0, 0), 12),
                Oval(0, 0.72f, 0, new(2.0f, 4.3f), new(1.2f, 2.6f), 0.30f, Hull, 0f, new(0.06f, 0, 0), 12), Oval(0, 1.02f, 0.05f, new(1.1f, 1.6f), new(0.9f, 1.3f), 0.32f, Glass, 0.35f, new(0.06f, 0, 0), 10),
                Oval(0, 1.26f, 0.05f, new(0.9f, 1.3f), new(0.35f, 0.5f), 0.20f, Glass, 0.45f, new(0.06f, 0, 0), 10), Box(0.35f, 0.84f, 1.35f, 0.5f, 0.10f, 0.7f, Black, 0f, new(0.25f, 0.3f, -0.35f))
            };
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.Tau * (i + 0.5f) / 8f;
                blocks.Add(Round(Mathf.Cos(angle) * 0.86f, 0.68f - Mathf.Sin(angle) * 0.10f, Mathf.Sin(angle) * 1.85f, 0.24f, 0.18f, 0.12f, i % 3 == 0 ? Black : i % 2 == 0 ? Glow : Pink, i % 3 == 0 ? 0f : 1f, default, 6));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Jeep()
        {
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 0.58f, 0, 1.8f, 0.40f, 4.2f, Olive), Box(0, 0.86f, -1.35f, 1.7f, 0.18f, 1.4f, Olive.Lightened(0.05f)), Box(0, 1.08f, -0.55f, 1.6f, 0.36f, 0.08f, Glass, 0.1f, new(0.25f, 0, 0)), Box(0, 0.86f, 0.1f, 1.4f, 0.2f, 0.5f, Black),
                Taper(0, 1.08f, 1.15f, new(1.8f, 1.8f), new(1.5f, 1.6f), 0.62f, OliveDark), Round(0, 1.0f, -1.35f, 0.7f, 0.7f, 0.06f, White, 0f, default, 5), Round(0, 0.6f, 2.16f, 0.6f, 0.6f, 0.12f, Black, 0f, AlongZ),
                Box(-0.6f, 0.62f, -2.12f, 0.3f, 0.2f, 0.06f, new Color("fff2b0"), 0.9f), Box(0.6f, 0.62f, -2.12f, 0.3f, 0.2f, 0.06f, new Color("fff2b0"), 0.9f)
            };
            foreach (float x in new[] { -0.86f, 0.86f })
            {
                foreach (float z in new[] { -1.4f, 1.35f }) blocks.Add(Round(x, 0.38f, z, 0.76f, 0.76f, 0.28f, Black, 0f, AlongX));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Bunker()
        {
            var blocks = new List<LowPoly.Block>
            {
                Taper(0, 0.9f, 0, new(2.6f, 6f), new(2.3f, 5.6f), 1.8f, Concrete), Taper(0, 1.95f, 0, new(2.5f, 5.8f), new(1.7f, 5.0f), 0.3f, ConcreteDark), Box(0, 0.8f, 2.92f, 1.2f, 1.5f, 0.12f, HullDark),
                Box(0, 0.8f, 2.99f, 0.12f, 1.5f, 0.02f, Glow, 1f), Box(0, 1.25f, 0, 2.5f, 0.22f, 4.4f, Glow, 0.8f), Round(-0.3f, 2.14f, -1.6f, 0.9f, 0.8f, 0.12f, HullDark), Round(-0.3f, 2.2f, -1.6f, 0.5f, 0.5f, 0.06f, Red, 0.8f),
                Box(0.2f, 2.12f, 1.2f, 0.9f, 0.08f, 1.4f, OliveDark)
            };
            for (float z = -2.0f; z <= 2.01f; z += 1.0f) blocks.Add(Box(0, 1.25f, z, 2.54f, 0.26f, 0.14f, ConcreteDark));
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
                    blocks.Add(Taper(x, 0.12f + row * 0.22f, 0, new(0.66f, 0.76f - row * 0.1f), new(0.54f, 0.56f - row * 0.1f), 0.23f, i % 2 == 0 ? Sand : SandDark.Lightened(0.1f)));
                }
            }
            return blocks;
        }
    }
}
