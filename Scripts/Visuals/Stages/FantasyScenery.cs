using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>A storybook meadow: giant mushrooms, a castle ruin, treasure and hay carts.</summary>
    public static class FantasyScenery
    {
        private static readonly Color Stone = new("b9b4c6"), StoneDark = new("8a859c"), Wood = new("a8743f"), WoodDark = new("6f4a28"), Gold = new("ffcf3a"), Straw = new("e8c65a"),
            Stem = new("f5ead2"), Cap = new("e8443a"), CapBlue = new("5a7ae8"), Spot = new("fff6e6"), Moss = new("5f9f3a"), Gem = new("5ae0ff"), GemPink = new("ff6ad0"), Banner = new("7a3fd0"),
            Iron = new("5f6470"), Leaf = new("4fa03a");

        public static LowPoly.Block WallCap(int i) => i % 2 == 0
            ? Box(0, 0.24f, 0, 0.8f, 0.48f, 0.70f, Stone)
            : Box(0, 0.03f, 0, 0.8f, 0.06f, 0.66f, StoneDark);

        public static void Details(List<LowPoly.Block> blocks)
        {
            Color[] petals = { new("ff6a8a"), new("ffe25a"), new("ffffff"), new("b07aff") };
            StageLook.Scatter(31, 260, (x, z, r) =>
            {
                bool road = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < ArenaLayout.RoadHalfWidth + 0.5f;
                float turn = r.NextSingle() * 3f;
                if (road)
                {
                    blocks.Add(Round(x, 0.010f, z, 0.6f + r.NextSingle() * 0.6f, 0.55f, 0.02f, r.Next(2) == 0 ? new Color("e6c684") : new Color("c79f58"), 0f, new(0, turn, 0), 6));
                }
                else if (r.Next(5) < 2)
                {
                    Color petal = petals[r.Next(petals.Length)];
                    blocks.Add(Round(x, 0.10f, z, 0.10f, 0.26f, 0.06f, petal, 0.1f, default, 5));
                    blocks.Add(Box(x, 0.14f, z, 0.08f, 0.03f, 0.08f, Gold));
                    blocks.Add(Box(x, 0.04f, z, 0.03f, 0.08f, 0.03f, Leaf));
                }
                else blocks.Add(Taper(x, 0.10f, z, new(0.26f, 0.12f), new(0.06f, 0.02f), 0.20f, r.Next(2) == 0 ? Leaf : new Color("8ad45a"), 0f, new(0, turn, 0)));
            });
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => HayCart(),
            PropKind.Container => CastleRuin(),
            PropKind.Dumpster => new() // an oversized treasure chest, open
            {
                Box(0, 0.42f, 0.05f, 2.1f, 0.84f, 1.1f, Wood), Box(0, 0.86f, 0.05f, 2.0f, 0.10f, 1.0f, Gold, 0.25f), Taper(0, 1.0f, 0.1f, new(1.7f, 0.7f), new(0.7f, 0.3f), 0.22f, Gold, 0.3f),
                Box(0, 1.10f, -0.48f, 2.15f, 0.56f, 0.2f, Wood, 0f, new(-0.25f, 0, 0)), Box(-0.8f, 0.43f, 0.05f, 0.16f, 0.88f, 1.16f, Gold), Box(0.8f, 0.43f, 0.05f, 0.16f, 0.88f, 1.16f, Gold),
                Box(0, 0.62f, 0.62f, 0.26f, 0.3f, 0.06f, Iron), Taper(0.45f, 1.12f, 0.15f, new(0.22f, 0.22f), Vector2.Zero, 0.24f, GemPink, 0.6f), Taper(-0.35f, 1.12f, 0.0f, new(0.2f, 0.2f), Vector2.Zero, 0.22f, Gem, 0.6f)
            },
            PropKind.Crates => Crystals(index % 2 == 0 ? Gem : GemPink),
            PropKind.LampPost => new() // a tall glowing toadstool
            {
                Round(0, 0.12f, 0, 0.42f, 0.30f, 0.24f, Moss), Round(0.02f, 1.6f, 0, 0.24f, 0.14f, 3.0f, Stem), Round(0, 3.1f, 0, 0.9f, 1.0f, 0.10f, new Color("ffd0f0"), 0.9f),
                Round(0, 3.26f, 0, 1.0f, 0.70f, 0.24f, new Color("d050c0"), 0.35f), Round(0, 3.45f, 0, 0.70f, 0.20f, 0.16f, new Color("d050c0"), 0.35f)
            },
            PropKind.Barrier => new() // wooden fence
            {
                Box(-1.1f, 0.35f, 0, 0.18f, 0.7f, 0.2f, WoodDark), Box(0, 0.35f, 0, 0.18f, 0.7f, 0.2f, WoodDark), Box(1.1f, 0.35f, 0, 0.18f, 0.7f, 0.2f, WoodDark),
                Box(0, 0.52f, 0.02f, 2.6f, 0.16f, 0.12f, Wood, 0f, new(0, 0, 0.02f)), Box(0, 0.25f, 0.02f, 2.6f, 0.16f, 0.12f, Wood, 0f, new(0, 0, -0.02f)),
                Taper(-0.6f, 0.12f, 0.12f, new(0.7f, 0.3f), new(0.4f, 0.1f), 0.24f, Leaf), Taper(0.6f, 0.12f, -0.12f, new(0.7f, 0.3f), new(0.4f, 0.1f), 0.24f, Leaf)
            },
            PropKind.Sandbags => new() // mossy fallen log
            {
                Round(0, 0.34f, 0, 0.68f, 0.62f, 2.7f, WoodDark, 0f, AlongX), Round(-1.36f, 0.34f, 0, 0.5f, 0.5f, 0.06f, Straw, 0f, AlongX), Round(1.36f, 0.34f, 0, 0.46f, 0.46f, 0.06f, Straw, 0f, AlongX),
                Box(-0.3f, 0.64f, 0, 1.3f, 0.10f, 0.42f, Moss), Box(0.7f, 0.62f, 0.05f, 0.6f, 0.10f, 0.36f, Moss), Round(-0.9f, 0.70f, 0.05f, 0.08f, 0.08f, 0.10f, Stem), Round(-0.9f, 0.78f, 0.05f, 0.30f, 0.08f, 0.10f, Cap),
                Round(0.35f, 0.70f, -0.1f, 0.08f, 0.08f, 0.10f, Stem), Round(0.35f, 0.78f, -0.1f, 0.26f, 0.08f, 0.10f, Cap)
            },
            PropKind.Planter => GiantMushroom(index % 2 == 0 ? Cap : CapBlue),
            _ => new() // mossy boulders around a spring
            {
                Round(-0.4f, 0.24f, 0.1f, 1.4f, 0.9f, 0.48f, StoneDark, 0f, default, 7), Round(-0.4f, 0.50f, 0.1f, 0.9f, 0.6f, 0.10f, Moss, 0f, default, 7), Round(0.6f, 0.18f, -0.4f, 0.9f, 0.6f, 0.36f, Stone, 0f, default, 6),
                Round(0.55f, 0.06f, 0.4f, 1.1f, 1.0f, 0.12f, StoneDark), Round(0.55f, 0.12f, 0.4f, 0.85f, 0.85f, 0.04f, Gem, 0.4f), Taper(-0.9f, 0.3f, -0.55f, new(0.24f, 0.24f), Vector2.Zero, 0.6f, Gem, 0.4f, new(0.2f, 0, 0.3f))
            }
        };

        private static List<LowPoly.Block> HayCart()
        {
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 0.62f, 0.2f, 1.7f, 0.14f, 3.6f, WoodDark), Box(-0.86f, 0.84f, 0.2f, 0.10f, 0.42f, 3.6f, Wood), Box(0.86f, 0.84f, 0.2f, 0.10f, 0.42f, 3.6f, Wood), Box(0, 0.84f, 2.0f, 1.7f, 0.42f, 0.1f, Wood), Box(0, 0.84f, -1.6f, 1.7f, 0.42f, 0.1f, Wood),
                Taper(0, 0.98f, 0.2f, new(1.6f, 3.4f), new(1.3f, 2.8f), 0.5f, Straw), Taper(0.05f, 1.3f, 0.3f, new(1.2f, 2.4f), new(0.6f, 1.5f), 0.2f, Straw.Lightened(0.15f)),
                Box(-0.45f, 0.55f, -1.95f, 0.10f, 0.10f, 0.6f, Wood), Box(0.45f, 0.55f, -1.95f, 0.10f, 0.10f, 0.6f, Wood), Box(0.4f, 1.3f, -0.6f, 0.06f, 0.06f, 1.4f, WoodDark, 0f, new(0.3f, 0.5f, 0))
            };
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                foreach (float z in new[] { -0.9f, 1.3f })
                {
                    blocks.Add(Round(x, 0.45f, z, 0.9f, 0.9f, 0.10f, WoodDark, 0f, AlongX, 10));
                    blocks.Add(Round(x, 0.45f, z, 0.28f, 0.28f, 0.14f, Gold, 0f, AlongX));
                }
            }
            return blocks;
        }

        private static List<LowPoly.Block> CastleRuin()
        {
            var blocks = new List<LowPoly.Block> { Box(0, 0.12f, 0, 2.6f, 0.24f, 6f, StoneDark), Box(0, 0.95f, 0, 2.2f, 1.6f, 5.4f, Stone), Box(0, 1.76f, 0, 2.5f, 0.12f, 5.8f, StoneDark) };
            for (int i = 0; i < 5; i++)
            {
                foreach (float x in new[] { -1.02f, 1.02f }) blocks.Add(Box(x, 2.0f, -2.5f + 1.25f * i, 0.44f, 0.40f, 0.62f, Stone));
            }
            foreach (float z in new[] { -1.5f, 1.5f })
            {
                blocks.Add(Box(0, 1.0f, z, 2.28f, 1.1f, 0.7f, Banner));
                blocks.Add(Box(0, 1.0f, z, 2.32f, 0.3f, 0.3f, Gold));
            }
            blocks.Add(Box(0, 0.7f, 0, 2.26f, 0.9f, 0.7f, WoodDark)); // doors
            blocks.Add(Taper(-0.2f, 1.88f, 0.6f, new(1.2f, 1.6f), new(0.7f, 1.0f), 0.16f, Moss));
            blocks.Add(Round(0.3f, 1.95f, -1.4f, 0.6f, 0.5f, 0.3f, Wood));
            return blocks;
        }

        private static List<LowPoly.Block> Crystals(Color gem) => new()
        {
            Round(0, 0.12f, 0, 1.5f, 1.3f, 0.24f, StoneDark, 0f, default, 7),
            Round(0, 0.75f, 0, 0.62f, 0.50f, 1.1f, gem, 0.35f, default, 6), Round(0, 1.42f, 0, 0.50f, 0f, 0.36f, gem.Lightened(0.3f), 0.35f, default, 6),
            Round(-0.42f, 0.5f, 0.15f, 0.42f, 0f, 1.0f, gem, 0.35f, new(0.1f, 0, 0.40f), 6), Round(0.44f, 0.46f, 0.1f, 0.44f, 0f, 0.95f, gem.Darkened(0.15f), 0.35f, new(0, 0, -0.42f), 6),
            Round(0.05f, 0.42f, 0.44f, 0.36f, 0f, 0.8f, gem, 0.35f, new(0.5f, 0, 0), 6), Round(0.1f, 0.42f, -0.44f, 0.36f, 0f, 0.8f, gem.Darkened(0.15f), 0.35f, new(-0.5f, 0, 0), 6)
        };

        private static List<LowPoly.Block> GiantMushroom(Color cap)
        {
            var blocks = new List<LowPoly.Block>
            {
                Round(0, 0.26f, 0, 2.3f, 1.9f, 0.52f, Moss, 0f, default, 10), Round(0, 1.2f, 0, 0.75f, 0.50f, 1.5f, Stem), Round(0, 1.95f, 0, 1.6f, 2.1f, 0.14f, Stem.Darkened(0.12f), 0f, default, 10),
                Round(0, 2.18f, 0, 2.2f, 1.7f, 0.34f, cap, 0f, default, 10), Round(0, 2.50f, 0, 1.7f, 0.8f, 0.32f, cap, 0f, default, 10), Round(0, 2.70f, 0, 0.8f, 0.3f, 0.10f, cap.Lightened(0.1f), 0f, default, 10),
                Round(0, 2.76f, 0.02f, 0.36f, 0.3f, 0.05f, Spot), Round(-0.75f, 0.62f, 0.6f, 0.14f, 0.10f, 0.24f, Stem), Round(-0.75f, 0.78f, 0.6f, 0.46f, 0.12f, 0.16f, cap)
            };
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.05f + 0.4f;
                blocks.Add(Round(Mathf.Cos(angle) * 0.66f, 2.51f, Mathf.Sin(angle) * 0.66f, 0.36f, 0.30f, 0.08f, Spot, 0f, new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle)) * 0.62f, 7));
            }
            return blocks;
        }
    }
}
