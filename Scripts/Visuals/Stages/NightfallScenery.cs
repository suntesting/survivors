using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>The grounds of a haunted manor: graves, hedges, a crypt and black coaches.</summary>
    public static class NightfallScenery
    {
        private static readonly Color Stone = new("8a86a0"), StoneDark = new("5d5974"), Moss = new("4f6a4a"), Hedge = new("2f5a3c"), HedgeLight = new("3f7549"),
            Iron = new("23212e"), Flame = new("c77aff"), Candle = new("ffb04a"), Wood = new("5a3a34"), WoodDark = new("3a2524"), Coach = new("2a2036"),
            Trim = new("d0a040"), Curtain = new("8e1230"), Bark = new("3d3140"), Earth = new("3a2f34"), Leaf = new("8a4a2a");

        public static LowPoly.Block WallCap(int i) => i % 2 == 0
            ? Taper(0, 0.30f, 0, new(0.30f, 0.30f), Vector2.Zero, 0.7f, Iron)
            : Box(0, 0.08f, 0, 0.9f, 0.16f, 0.75f, StoneDark);

        public static void Details(List<LowPoly.Block> blocks)
        {
            StageLook.Scatter(11, 170, (x, z, r) =>
            {
                bool road = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < ArenaLayout.RoadHalfWidth;
                float turn = r.NextSingle() * 3f;
                if (road) blocks.Add(Box(x, 0.010f, z, 0.5f + r.NextSingle() * 0.5f, 0.02f, 0.45f, r.Next(2) == 0 ? new Color("565166") : new Color("403c4c"), 0f, new(0, turn, 0)));
                else if (r.Next(3) == 0) blocks.Add(Box(x, 0.02f, z, 0.18f, 0.03f, 0.13f, Leaf, 0f, new(0, turn, 0)));
                else blocks.Add(Taper(x, 0.08f, z, new(0.22f, 0.10f), new(0.05f, 0.02f), 0.16f, Moss, 0f, new(0, turn, 0)));
            });
            StageLook.Scatter(12, 26, (x, z, r) => // little clusters of candles
            {
                blocks.Add(Round(x, 0.08f, z, 0.12f, 0.10f, 0.16f, new Color("e8dcc0")));
                blocks.Add(Taper(x, 0.20f, z, new(0.06f, 0.06f), new(0.01f, 0.01f), 0.10f, Candle, 1f));
                blocks.Add(Round(x + 0.14f, 0.05f, z + 0.08f, 0.10f, 0.09f, 0.10f, new Color("e8dcc0")));
            }, onRoads: false);
        }

        public static List<LowPoly.Block> Prop(PropKind kind, int index) => kind switch
        {
            PropKind.Car => HorseDrawnCoach(),
            PropKind.Container => Crypt(),
            PropKind.Dumpster => new() // stone tomb with a knight's sword on the lid
            {
                Box(0, 0.10f, 0, 2.2f, 0.20f, 1.2f, StoneDark), Taper(0, 0.62f, 0, new(1.95f, 0.95f), new(2.0f, 1.0f), 0.85f, Stone),
                Taper(0, 1.15f, 0, new(2.2f, 1.2f), new(1.9f, 0.9f), 0.22f, StoneDark), Taper(0, 1.32f, 0, new(1.4f, 0.55f), new(1.2f, 0.4f), 0.14f, Stone),
                Box(0.1f, 1.41f, 0, 1.2f, 0.04f, 0.10f, Trim), Box(-0.35f, 1.41f, 0, 0.10f, 0.05f, 0.42f, Trim)
            },
            PropKind.Crates => new() // coffins on end and stacked
            {
                Taper(0, 0.28f, 0.1f, new(1.35f, 1.15f), new(1.4f, 1.2f), 0.5f, Wood), Box(0, 0.56f, 0.1f, 1.4f, 0.08f, 1.2f, WoodDark),
                Taper(0.02f, 0.85f, -0.05f, new(1.25f, 0.9f), new(1.3f, 0.95f), 0.5f, Wood), Box(0.02f, 1.13f, -0.05f, 1.34f, 0.08f, 0.98f, WoodDark),
                Box(0, 1.20f, -0.05f, 0.7f, 0.05f, 0.12f, Trim), Box(-0.12f, 1.20f, -0.05f, 0.12f, 0.05f, 0.5f, Trim),
                Taper(0.25f, 1.36f, -0.1f, new(0.3f, 0.3f), new(0.24f, 0.22f), 0.24f, new Color("e8dfc8")) // a skull
            },
            PropKind.LampPost => new()
            {
                Taper(0, 0.15f, 0, new(0.4f, 0.4f), new(0.22f, 0.22f), 0.3f, StoneDark), Taper(0, 1.7f, 0, new(0.12f, 0.12f), new(0.08f, 0.08f), 2.9f, Iron),
                Box(0, 2.9f, 0, 0.7f, 0.06f, 0.06f, Iron), Taper(0, 3.22f, 0, new(0.20f, 0.20f), new(0.36f, 0.36f), 0.36f, Flame, 1f), Taper(0, 3.50f, 0, new(0.5f, 0.5f), Vector2.Zero, 0.3f, Iron)
            },
            PropKind.Barrier => new() // clipped hedge
            {
                Taper(0, 0.30f, 0, new(2.55f, 0.55f), new(2.5f, 0.55f), 0.6f, Hedge),
                Box(-0.8f, 0.62f, 0, 0.75f, 0.14f, 0.45f, HedgeLight), Box(0.1f, 0.61f, 0.02f, 0.8f, 0.12f, 0.42f, Hedge.Lightened(0.05f)), Box(0.9f, 0.62f, 0, 0.6f, 0.14f, 0.45f, HedgeLight)
            },
            PropKind.Sandbags => Graves(index),
            PropKind.Planter => new() // a bare tree in a ring of stones
            {
                Round(0, 0.24f, 0, 2.3f, 2.1f, 0.48f, StoneDark), Round(0, 0.50f, 0, 1.8f, 1.7f, 0.10f, Earth),
                Taper(0, 1.4f, 0, new(0.34f, 0.34f), new(0.18f, 0.18f), 1.8f, Bark), Taper(0.42f, 2.5f, 0, new(0.14f, 0.14f), new(0.04f, 0.04f), 1.3f, Bark, 0f, new(0, 0, -0.75f)),
                Taper(-0.45f, 2.45f, 0.1f, new(0.14f, 0.14f), new(0.04f, 0.04f), 1.3f, Bark, 0f, new(0.15f, 0, 0.85f)), Taper(0, 2.6f, -0.35f, new(0.13f, 0.13f), new(0.03f, 0.03f), 1.1f, Bark, 0f, new(-0.7f, 0, 0)),
                Taper(0.1f, 2.4f, 0.4f, new(0.12f, 0.12f), new(0.03f, 0.03f), 1.0f, Bark, 0f, new(0.9f, 0, 0)), Taper(0.95f, 0.70f, 0.2f, new(0.24f, 0.24f), new(0.2f, 0.2f), 0.2f, Candle, 0.5f)
            },
            _ => new() // an open grave's heap of earth
            {
                Taper(-0.1f, 0.18f, 0, new(2.1f, 1.7f), new(1.3f, 0.9f), 0.36f, Earth), Taper(-0.2f, 0.45f, 0.1f, new(1.2f, 0.8f), new(0.5f, 0.3f), 0.2f, Earth.Lightened(0.07f)),
                Taper(0.75f, 0.36f, -0.45f, new(0.5f, 0.16f), new(0.42f, 0.14f), 0.62f, Stone, 0f, new(0, 0.4f, 0.25f)), Box(-0.5f, 0.42f, -0.4f, 0.08f, 0.06f, 0.7f, new Color("e8dfc8"), 0f, new(0.3f, 0.6f, 0))
            }
        };

        private static List<LowPoly.Block> HorseDrawnCoach()
        {
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 0.42f, 0, 1.4f, 0.16f, 4.0f, Iron), Taper(0, 0.90f, 0.5f, new(1.5f, 2.3f), new(1.85f, 2.6f), 0.8f, Coach), Taper(0, 1.36f, 0.5f, new(1.95f, 2.7f), new(1.2f, 1.9f), 0.14f, Curtain),
                Box(0, 1.0f, 0.5f, 1.82f, 0.36f, 1.0f, Curtain), Box(0, 0.76f, -1.25f, 1.3f, 0.5f, 0.6f, Wood), Box(0, 1.05f, -1.1f, 1.3f, 0.4f, 0.14f, WoodDark), Box(0, 0.45f, -2.0f, 0.12f, 0.1f, 0.5f, Wood),
                Box(0, 1.28f, 0.5f, 1.98f, 0.05f, 2.72f, Trim), Taper(-0.8f, 0.98f, -0.92f, new(0.16f, 0.16f), new(0.22f, 0.22f), 0.26f, Candle, 1f), Taper(0.8f, 0.98f, -0.92f, new(0.16f, 0.16f), new(0.22f, 0.22f), 0.26f, Candle, 1f)
            };
            foreach (float x in new[] { -0.92f, 0.92f })
            {
                blocks.Add(Round(x, 0.52f, 1.35f, 1.04f, 1.04f, 0.12f, WoodDark, 0f, AlongX, 10));
                blocks.Add(Round(x, 0.40f, -1.45f, 0.8f, 0.8f, 0.12f, WoodDark, 0f, AlongX, 10));
                blocks.Add(Round(x * 1.02f, 0.52f, 1.35f, 0.3f, 0.3f, 0.14f, Trim, 0f, AlongX));
                blocks.Add(Round(x * 1.02f, 0.40f, -1.45f, 0.24f, 0.24f, 0.14f, Trim, 0f, AlongX));
            }
            return blocks;
        }

        private static List<LowPoly.Block> Crypt()
        {
            var blocks = new List<LowPoly.Block>
            {
                Box(0, 0.12f, 0, 2.6f, 0.24f, 6f, StoneDark), Box(0, 0.98f, 0, 2.2f, 1.5f, 5.5f, Stone), Taper(0, 1.98f, 0, new(2.6f, 6f), new(0.5f, 5.6f), 0.5f, StoneDark),
                Box(0, 0.85f, 2.78f, 1.1f, 1.3f, 0.08f, Iron), Box(0, 0.85f, -2.78f, 1.1f, 1.3f, 0.08f, Iron), Box(0, 2.22f, 0, 0.16f, 0.12f, 1.1f, Trim), Box(0, 2.22f, 0.15f, 0.7f, 0.12f, 0.16f, Trim)
            };
            for (float z = -2.4f; z <= 2.41f; z += 1.6f)
            {
                foreach (float x in new[] { -1.16f, 1.16f }) blocks.Add(Taper(x, 0.98f, z, new(0.24f, 0.30f), new(0.20f, 0.24f), 1.5f, StoneDark));
            }
            foreach (float z in new[] { -1.6f, 0f, 1.6f }) blocks.Add(Box(0, 1.1f, z, 2.24f, 0.7f, 0.5f, Flame, 0.6f)); // lit windows
            return blocks;
        }

        private static List<LowPoly.Block> Graves(int index)
        {
            var blocks = new List<LowPoly.Block> { Taper(0, 0.06f, 0, new(2.8f, 0.8f), new(2.6f, 0.6f), 0.12f, Earth) };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.05f + 0.7f * i, lean = 0.12f * Mathf.Sin(i * 2.3f + index);
                blocks.Add(Box(x, 0.32f, 0, 0.48f, 0.46f, 0.18f, i % 2 == 0 ? Stone : StoneDark.Lightened(0.1f), 0f, new(lean, 0, lean)));
                blocks.Add(Taper(x, 0.60f, 0, new(0.48f, 0.18f), new(0.22f, 0.16f), 0.14f, i % 2 == 0 ? Stone : StoneDark.Lightened(0.1f), 0f, new(lean, 0, lean)));
                blocks.Add(Taper(x, 0.16f, 0.24f, new(0.3f, 0.2f), new(0.1f, 0.1f), 0.12f, Moss));
            }
            return blocks;
        }
    }
}
