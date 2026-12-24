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
        /// <summary>One coloured, optionally glowing (0-1) tapered box within a merged mesh.</summary>
        public readonly record struct Block(Vector3 Position, Vector2 Bottom, Vector2 Top, float Height, Color Color, float Glow);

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
                AddTaperedBox(st, block.Position, block.Bottom, block.Top, block.Height);
            }
            return MergedMeshes[key] = st.Commit();
        }

        private static readonly Dictionary<(Vector2, Vector2, float), ArrayMesh> Meshes = new();
        private static readonly Dictionary<(Color, float), StandardMaterial3D> Materials = new();
        private static readonly Dictionary<Color, StandardMaterial3D> DiscMaterials = new();

        /// <summary>A box, centred on its origin, whose top and bottom (width, depth) can differ.</summary>
        public static ArrayMesh TaperedBox(Vector2 bottom, Vector2 top, float height)
        {
            if (Meshes.TryGetValue((bottom, top, height), out var cached)) return cached;

            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            AddTaperedBox(st, Vector3.Zero, bottom, top, height);
            return Meshes[(bottom, top, height)] = st.Commit();
        }

        private static void AddTaperedBox(SurfaceTool st, Vector3 center, Vector2 bottom, Vector2 top, float height)
        {
            float h = height / 2f;
            Vector3 Corner(Vector2 size, float y, int x, int z) => new(size.X / 2f * x, y, size.Y / 2f * z);
            Vector3[] b = { Corner(bottom, -h, -1, -1), Corner(bottom, -h, 1, -1), Corner(bottom, -h, 1, 1), Corner(bottom, -h, -1, 1) };
            Vector3[] t = { Corner(top, h, -1, -1), Corner(top, h, 1, -1), Corner(top, h, 1, 1), Corner(top, h, -1, 1) };

            AddQuad(st, center, b[0], b[1], b[2], b[3]);
            AddQuad(st, center, t[0], t[1], t[2], t[3]);
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                AddQuad(st, center, b[i], b[next], t[next], t[i]);
            }
        }

        public static StandardMaterial3D Paint(Color color, float glow = 0f)
        {
            if (Materials.TryGetValue((color, glow), out var cached)) return cached;
            var material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.9f };
            if (glow > 0f)
            {
                material.EmissionEnabled = true;
                material.Emission = color;
                material.EmissionEnergyMultiplier = glow;
            }
            return Materials[(color, glow)] = material;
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

        private static void AddQuad(SurfaceTool st, Vector3 center, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Godot's front faces wind clockwise; each box surrounds its centre, so
            // flip any quad whose normal points inwards.
            Vector3 normal = (c - a).Cross(b - a).Normalized();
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
