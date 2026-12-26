using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Flat-shaded low-poly building blocks. Meshes and materials are cached and
    /// shared, so the engine can batch identical parts across a whole horde.
    /// </summary>
    public static class LowPoly
    {
        /// <summary>
        /// One coloured, optionally glowing (0-1) tapered box within a merged mesh. More than
        /// four Sides makes it round, with the sizes as diameters. Tilt turns it (Euler, radians).
        /// </summary>
        public readonly record struct Block(Vector3 Position, Vector2 Bottom, Vector2 Top, float Height, Color Color, float Glow,
            int Sides = 4, Vector3 Tilt = default);

        private static readonly Dictionary<string, ArrayMesh> MergedMeshes = new();
        private static ShaderMaterial _blockMaterial;

        /// <summary>
        /// The one material every merged mesh uses. Colour comes from the vertices;
        /// vertex alpha holds the inverse of the glow, so plain parts stay opaque white-alpha.
        /// </summary>
        public static ShaderMaterial BlockMaterial => _blockMaterial ??= new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = @"shader_type spatial;
void fragment() {
    ALBEDO = COLOR.rgb;
    ROUGHNESS = 0.9;
    EMISSION = COLOR.rgb * (1.0 - COLOR.a) * 2.5;
}"
            }
        };

        /// <summary>A single block, centred on its origin, for shots and particles.</summary>
        public static ArrayMesh Single(Vector2 bottom, Vector2 top, float height, Color color, float glow = 0f) =>
            Merge(new List<Block> { new(Vector3.Zero, bottom, top, height, color, glow) });

        /// <summary>Several blocks as a single mesh, shared between identical characters.</summary>
        public static ArrayMesh Merge(List<Block> blocks)
        {
            string key = string.Join("|", blocks);
            if (MergedMeshes.TryGetValue(key, out var cached)) return cached;

            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var block in blocks)
            {
                st.SetColor(new Color(block.Color.SrgbToLinear(), 1f - block.Glow));
                AddBlock(st, block);
            }
            return MergedMeshes[key] = st.Commit();
        }

        private static readonly Dictionary<Color, StandardMaterial3D> DiscMaterials = new();

        private static void AddBlock(SurfaceTool st, Block block)
        {
            int sides = block.Sides;
            // A box reaches its corners at 45 degrees; a round block has its points on the ellipse.
            float reach = sides == 4 ? Mathf.Sqrt2 : 1f;
            Basis turn = Basis.FromEuler(block.Tilt);
            Vector3[] Outline(Vector2 size, float y)
            {
                var points = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = Mathf.Tau * (i + 0.5f) / sides;
                    points[i] = turn * new Vector3(Mathf.Cos(angle) * size.X / 2f * reach, y, Mathf.Sin(angle) * size.Y / 2f * reach);
                }
                return points;
            }
            Vector3[] b = Outline(block.Bottom, -block.Height / 2f), t = Outline(block.Top, block.Height / 2f);
            Vector3 up = turn * Vector3.Up * block.Height / 2f;

            if (sides == 4)
            {
                AddQuad(st, block.Position, b[0], b[1], b[2], b[3]);
                AddQuad(st, block.Position, t[0], t[1], t[2], t[3]);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                if (sides != 4)
                {
                    AddTriangle(st, block.Position, b[i], b[next], -up);
                    AddTriangle(st, block.Position, t[i], t[next], up);
                }
                AddQuad(st, block.Position, b[i], b[next], t[next], t[i]);
            }
        }

        /// <summary>A soft dark disc under a character: far cheaper than real-time shadows.</summary>
        public static MeshInstance3D BlobShadow(float diameter)
        {
            var shadow = SoftDisc(diameter, new Color(0, 0, 0, 0.55f));
            shadow.Position = new Vector3(0, 0.03f, 0);
            return shadow;
        }

        /// <summary>A flat disc on the ground that fades out towards its edge.</summary>
        public static MeshInstance3D SoftDisc(float diameter, Color color)
        {
            if (!DiscMaterials.TryGetValue(color, out var material))
            {
                DiscMaterials[color] = material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    AlbedoTexture = new GradientTexture2D
                    {
                        Width = 64,
                        Height = 64,
                        Fill = GradientTexture2D.FillEnum.Radial,
                        FillFrom = new Vector2(0.5f, 0.5f),
                        FillTo = new Vector2(0.5f, 0f),
                        Gradient = new Gradient
                        {
                            Offsets = new[] { 0f, 1f },
                            Colors = new[] { color, new Color(color, 0f) }
                        }
                    }
                };
            }
            return new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = Vector2.One * diameter },
                MaterialOverride = material
            };
        }

        private static void AddTriangle(SurfaceTool st, Vector3 center, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            if (normal.Dot(a + b + c) < 0f)
            {
                (a, b) = (b, a);
                normal = -normal;
            }
            if (normal == Vector3.Zero) return; // the pointed end of a cone
            foreach (Vector3 vertex in new[] { a, b, c })
            {
                st.SetNormal(normal);
                st.AddVertex(center + vertex);
            }
        }

        private static void AddQuad(SurfaceTool st, Vector3 center, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Godot's front faces wind clockwise; each box surrounds its centre, so
            // flip any quad whose normal points inwards.
            // The diagonals, so that it also works when one end comes to a point.
            Vector3 normal = (c - a).Cross(b - d).Normalized();
            if (normal.Dot(a + b + c + d) < 0f)
            {
                (b, d) = (d, b);
                normal = -normal;
            }
            foreach (Vector3 vertex in new[] { a, b, c, a, c, d })
            {
                st.SetNormal(normal);
                st.AddVertex(center + vertex);
            }
        }
    }
}
