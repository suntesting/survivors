using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>
    /// Builds a stage's arena: ground, walls, every prop in <see cref="ArenaLayout"/>, and
    /// the television studio around it. What each stage looks like is in Stages/, and
    /// the studio is in Studio.cs. Collision is built separately, in Main.
    /// </summary>
    public static class Scenery
    {
        public static void Build(Node3D parent, StageId stage)
        {
            var look = StageLook.Of(stage);
            AddMesh(parent, Vector3.Zero, Ground(look));
            Studio.Build(parent, look);
            for (int i = 0; i < ArenaLayout.Props.Count; i++)
            {
                AddProp(parent, ArenaLayout.Props[i], look, i);
            }
        }

        private static void AddProp(Node3D parent, Prop prop, StageLook look, int index)
        {
            var node = AddMesh(parent, new Vector3(prop.X, 0, prop.Z), look.Prop(prop.Kind, index));
            if (prop.Turned) node.RotateY(Mathf.Pi / 2f);

            var shadow = LowPoly.BlobShadow(1f);
            shadow.Position = new Vector3(prop.X, 0.027f, prop.Z);
            shadow.Scale = new Vector3(prop.SizeX * 1.7f, 1f, prop.SizeZ * 1.7f);
            parent.AddChild(shadow);

            if (prop.Kind == PropKind.LampPost)
            {
                // Painted light: real-time lamp lights crashed the driver on Intel HD 520.
                var pool = LowPoly.SoftDisc(9f, new Color(look.LampGlow, 0.28f));
                pool.Position = new Vector3(prop.X, 0.026f, prop.Z);
                parent.AddChild(pool);
            }
        }

        private static List<LowPoly.Block> Ground(StageLook look)
        {
            const float size = ArenaLayout.HalfSize * 2f, road = ArenaLayout.RoadHalfWidth * 2f;
            var blocks = new List<LowPoly.Block>();

            // Thin layers, each a little higher than the last so they never flicker.
            void Layer(float x, float z, float width, float depth, float top, Color color) =>
                blocks.Add(Box(x, top - 0.05f, z, width, 0.1f, depth, color));

            float lot = (ArenaLayout.HalfSize - ArenaLayout.RoadHalfWidth) / 2f, lotCentre = ArenaLayout.RoadHalfWidth + lot;
            Layer(lotCentre, -lotCentre, lot * 2f, lot * 2f, 0f, look.NorthEast);
            Layer(-lotCentre, -lotCentre, lot * 2f, lot * 2f, 0f, look.NorthWest);
            Layer(-lotCentre, lotCentre, lot * 2f, lot * 2f, 0f, look.SouthWest);
            Layer(lotCentre, lotCentre, lot * 2f, lot * 2f, 0f, look.SouthEast);

            Layer(0, 0, road + 2.4f, size, 0.004f, look.Kerb);
            Layer(0, 0, size, road + 2.4f, 0.004f, look.Kerb);
            Layer(0, 0, road, size, 0.008f, look.Road);
            Layer(0, 0, size, road, 0.008f, look.Road);
            look.Details(blocks);
            return blocks;
        }

        public static MeshInstance3D AddMesh(Node3D parent, Vector3 position, List<LowPoly.Block> blocks)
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
