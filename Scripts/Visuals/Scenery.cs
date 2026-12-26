using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Builds the look of the city-block arena: ground, roads, surrounding wall,
    /// ruined buildings beyond it, and every prop in <see cref="ArenaLayout"/>.
    /// Collision is built separately, in Main.
    /// </summary>
    public static class Scenery
    {
        private const float WallThickness = 0.6f;

        private static readonly Color Dirt = new("4b4f3c"), Grass = new("4d5a38"), Asphalt = new("35383d"),
            Paving = new("66655f"), Concrete = new("85837b"), ConcreteDark = new("5f5e59"), Marking = new("b9b08a"),
            Rust = new("7a4a30"), Tyre = new("1b1c1f"), Glass = new("20303a"), Wood = new("8a6540"), WoodDark = new("5e4429"),
            Sand = new("a08e62"), Metal = new("3a3f45"), Lamp = new("ffcf7a"), Bark = new("4a3a2c"), Leaf = new("5b6b34"),
            Steel = new("2f6b52"), SteelDark = new("234f3d"), Brick = new("5a3a33"), Window = new("d9a650");
        private static readonly Color[] CarPaint = { new("8c3b32"), new("3f627d"), new("b0a58c"), new("5b6a4a") };

        public static void Build(Node3D parent, StageId stage)
        {
            AddMesh(parent, Vector3.Zero, Ground());
            AddMesh(parent, Vector3.Zero, Surroundings());
            for (int i = 0; i < ArenaLayout.Props.Count; i++)
            {
                AddProp(parent, ArenaLayout.Props[i], i);
            }
        }

        private static void AddProp(Node3D parent, Prop prop, int index)
        {
            var node = AddMesh(parent, new Vector3(prop.X, 0, prop.Z), PropBlocks(prop.Kind, index));
            if (prop.Turned) node.RotateY(Mathf.Pi / 2f);

            var shadow = LowPoly.BlobShadow(1f);
            shadow.Position = new Vector3(prop.X, 0.025f, prop.Z);
            shadow.Scale = new Vector3(prop.SizeX * 1.7f, 1f, prop.SizeZ * 1.7f);
            parent.AddChild(shadow);

            if (prop.Kind == PropKind.LampPost)
            {
                // Painted light: real-time lamp lights crashed the driver on Intel HD 520.
                var pool = LowPoly.SoftDisc(9f, new Color(Lamp, 0.28f));
                pool.Position = new Vector3(prop.X, 0.02f, prop.Z);
                parent.AddChild(pool);
            }
        }

        private static List<LowPoly.Block> Ground()
        {
            const float size = ArenaLayout.HalfSize * 2f, road = ArenaLayout.RoadHalfWidth * 2f;
            var blocks = new List<LowPoly.Block>();

            // Thin layers, each a little higher than the last so they never flicker.
            void Layer(float x, float z, float width, float depth, float top, Color color) =>
                blocks.Add(Box(x, top - 0.05f, z, width, 0.1f, depth, color));

            Layer(0, 0, 90f, 90f, -0.02f, Dirt);
            float lot = (ArenaLayout.HalfSize - ArenaLayout.RoadHalfWidth) / 2f, lotCentre = ArenaLayout.RoadHalfWidth + lot;
            Layer(lotCentre, -lotCentre, lot * 2f, lot * 2f, 0f, ConcreteDark);
            Layer(-lotCentre, -lotCentre, lot * 2f, lot * 2f, 0f, Grass);
            Layer(-lotCentre, lotCentre, lot * 2f, lot * 2f, 0f, Paving);
            Layer(lotCentre, lotCentre, lot * 2f, lot * 2f, 0f, new Color("44474b"));

            Layer(0, 0, road + 2.4f, size, 0.004f, Paving);
            Layer(0, 0, size, road + 2.4f, 0.004f, Paving);
            Layer(0, 0, road, size, 0.008f, Asphalt);
            Layer(0, 0, size, road, 0.008f, Asphalt);
            for (float d = 6.5f; d < ArenaLayout.HalfSize - 1f; d += 3f)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Layer(0, d * side, 0.18f, 1.5f, 0.012f, Marking);
                    Layer(d * side, 0, 1.5f, 0.18f, 0.012f, Marking);
                }
            }
            // Parking bays in the south-east lot.
            for (float x = 7f; x <= 15f; x += 4f) Layer(x, 11.3f, 0.12f, 5f, 0.004f, Marking);
            return blocks;
        }

        /// <summary>The perimeter wall and the buildings past it. The camera looks from the south, so that side stays low.</summary>
        private static List<LowPoly.Block> Surroundings()
        {
            const float half = ArenaLayout.HalfSize + WallThickness / 2f;
            var blocks = new List<LowPoly.Block>();
            for (float at = -22.5f; at <= 22.5f; at += 5f)
            {
                float height = 2.2f + 0.4f * Mathf.Sin(at * 1.7f); // broken, uneven top
                blocks.Add(Box(at, height / 2f, -half, 4.9f, height, WallThickness, Concrete));
                blocks.Add(Box(-half, height / 2f, at, WallThickness, height, 4.9f, Concrete));
                blocks.Add(Box(half, height / 2f, at, WallThickness, height, 4.9f, Concrete));
                blocks.Add(Box(at, 0.4f, half, 4.9f, 0.8f, WallThickness, Concrete));
                foreach (int side in new[] { -1, 1 })
                {
                    blocks.Add(Box(half * side, 1.2f, at + 2.5f, 0.9f, 2.4f, 0.5f, ConcreteDark));
                }
                blocks.Add(Box(at + 2.5f, 1.2f, -half, 0.5f, 2.4f, 0.9f, ConcreteDark));
            }

            for (int i = 0; i < 5; i++)
            {
                float at = -20f + i * 10f, height = 5f + i * 37 % 4 * 1.3f;
                Building(blocks, at, -30f, 8.5f, height, 8f, i);
                Building(blocks, -31f, at, 8f, height - 1f, 8.5f, i + 1);
                Building(blocks, 31f, at, 8f, height - 0.5f, 8.5f, i + 2);
            }
            return blocks;
        }

        private static void Building(List<LowPoly.Block> blocks, float x, float z, float width, float height, float depth, int seed)
        {
            Color walls = seed % 2 == 0 ? Brick : ConcreteDark;
            blocks.Add(Box(x, height / 2f, z, width, height, depth, walls));
            blocks.Add(Box(x, height + 0.15f, z, width + 0.4f, 0.3f, depth + 0.4f, Metal));
            for (int i = 0; i < 6; i++)
            {
                // Most windows are dark; the odd one is still lit.
                bool lit = (i * 5 + seed * 3) % 7 == 0;
                float along = (i % 3 - 1) * 2.4f, y = 1.8f + i / 3 * 2f;
                Color color = lit ? Window : Glass;
                float glow = lit ? 0.5f : 0f;
                if (x < -25f) blocks.Add(Box(x + width / 2f, y, z + along, 0.1f, 1f, 1.1f, color, glow));
                else if (x > 25f) blocks.Add(Box(x - width / 2f, y, z + along, 0.1f, 1f, 1.1f, color, glow));
                else blocks.Add(Box(x + along, y, z + depth / 2f, 1.1f, 1f, 0.1f, color, glow));
            }
        }

        private static List<LowPoly.Block> PropBlocks(PropKind kind, int index) => kind switch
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

        private static LowPoly.Block Box(float x, float y, float z, float width, float height, float depth, Color color, float glow = 0f) =>
            new(new Vector3(x, y, z), new Vector2(width, depth), new Vector2(width, depth), height, color, glow);

        private static LowPoly.Block Taper(float x, float y, float z, Vector2 bottom, Vector2 top, float height, Color color) =>
            new(new Vector3(x, y, z), bottom, top, height, color, 0f);

        private static MeshInstance3D AddMesh(Node3D parent, Vector3 position, List<LowPoly.Block> blocks)
        {
            var mesh = new MeshInstance3D
            {
                Mesh = LowPoly.Merge(blocks),
                MaterialOverride = LowPoly.BlockMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = position
            };
            parent.AddChild(mesh);
            return mesh;
        }
    }
}
