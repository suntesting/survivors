using Godot;
using System.Collections.Generic;
using static Survivors.Blocks;

namespace Survivors
{
    /// <summary>
    /// The show around the arena: walls with a lit entrance gate on each side, stands
    /// full of a cheering audience, screens, camera cranes, and spotlights wandering
    /// over the floor. Each side is built facing the same way and then turned.
    /// </summary>
    public static class Studio
    {
        private const float WallThickness = 0.6f, WallHeight = 1.9f, LowWallHeight = 0.7f;
        private const float GateHalfWidth = 4f, SideHalfLength = 23.5f;
        private const int Rows = 5;
        private const float RowDepth = 1.15f, RowRise = 0.55f, FirstRow = ArenaLayout.HalfSize + 1.6f;

        private static readonly Color Floor = new("14161f"), Frame = new("23262f"), Steel = new("565d6b"), Stand = new("262a3a"), StandDark = new("1b1e2b"),
            Bulb = new("fff0c0"), Camera = new("2c3038"), Lens = new("6fd0ff"), Tally = new("ff2a2a");
        private static readonly Color[] Clothes =
        {
            new("e8554a"), new("4a8fe8"), new("f2c23a"), new("5ac86a"), new("b86ae0"), new("f08a3c"), new("e8e4da"), new("3fb8b0"), new("e86aa8")
        };

        private static ShaderMaterial _crowdMaterial;
        private static ArrayMesh _fan;

        /// <summary>
        /// The audience: hops up and down at different times, and now and then a camera
        /// flashes. All on the graphics card, so that a thousand people cost no more than one.
        /// </summary>
        private static ShaderMaterial CrowdMaterial => _crowdMaterial ??= new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = @"shader_type spatial;
varying flat float flash;
varying flat vec3 skin;
varying float is_skin;
void vertex() {
    float id = float(INSTANCE_ID);
    float own = fract(sin(id * 12.9898) * 43758.5453);
    is_skin = step(0.72, VERTEX.y); // heads and hands, above the shoulders
    skin = mix(vec3(0.95, 0.68, 0.50), vec3(0.28, 0.15, 0.09), fract(own * 7.3));
    VERTEX.y += abs(sin(TIME * (2.5 + own * 2.5) + own * 40.0)) * 0.28 * step(0.35, own);
    VERTEX.x += sin(TIME * 2.0 + own * 20.0) * 0.05;
    flash = step(0.9965, fract(sin(id * 78.233 + floor(TIME * 6.0 + own * 6.0) * 3.17) * 9631.13));
}
void fragment() {
    vec3 color = is_skin > 0.5 ? skin : COLOR.rgb;
    ALBEDO = color;
    ROUGHNESS = 0.9;
    EMISSION = vec3(flash) + color * 0.12;
}"
            }
        };

        public static void Build(Node3D parent, StageLook look)
        {
            var fixedParts = new List<LowPoly.Block> { Box(0, -0.12f, 0, 110f, 0.1f, 110f, Floor) };
            StageFloor(fixedParts, look);
            for (int side = 0; side < 4; side++)
            {
                // North, west, south, east. The camera looks from the south, so that side stays low.
                float turn = side * Mathf.Pi / 2f;
                bool low = side == 2;
                var blocks = new List<LowPoly.Block>();
                Wall(blocks, look, low);
                Gate(blocks, look, low);
                Stands(blocks, look, low);
                Corner(blocks, look, low);
                foreach (var block in blocks)
                {
                    fixedParts.Add(block with { Position = block.Position.Rotated(Vector3.Up, turn), Tilt = block.Tilt + new Vector3(0, turn, 0) });
                }

                var holder = new Node3D { Rotation = new Vector3(0, turn, 0) };
                parent.AddChild(holder);
                holder.AddChild(Audience(low, side));
                foreach (int half in new[] { -1, 1 })
                {
                    var glow = LowPoly.SoftDisc(5f, new Color(half < 0 ? look.NeonA : look.NeonB, 0.4f));
                    glow.Position = new Vector3(2f * half, 0.033f, -ArenaLayout.HalfSize + 1.4f);
                    holder.AddChild(glow);
                }
                if (!low) holder.AddChild(Sign(side switch { 0 => "ON AIR", 1 => "APPLAUSE!", _ => "CASH PRIZES" }, look.NeonB));
            }
            Scenery.AddMesh(parent, Vector3.Zero, fixedParts);
            parent.AddChild(new ShowLights { ColorA = look.NeonA, ColorB = look.NeonB });
        }

        /// <summary>One person and one sign, so that their materials are ready before the first round.</summary>
        public static void WarmUp(Node3D parent, Vector3 position)
        {
            var crowd = Crowd(1);
            crowd.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.1f), Vector3.Zero));
            crowd.Multimesh.SetInstanceColor(0, Colors.White);
            parent.AddChild(crowd);
            crowd.GlobalPosition = position;
            var sign = Sign("ON AIR", Colors.White);
            parent.AddChild(sign);
            sign.GlobalPosition = position;
        }

        /// <summary>The show's emblem at the crossroads, and arrows leading in from the gates.</summary>
        private static void StageFloor(List<LowPoly.Block> blocks, StageLook look)
        {
            void Disc(float diameter, float top, Color color, float glow = 0f) => blocks.Add(Round(0, top - 0.01f, 0, diameter, diameter, 0.02f, color, glow, default, 32));
            // Above the paint and paving of any stage, but under the shadows.
            Disc(6.6f, 0.0215f, look.NeonA, 0.25f);
            Disc(6.2f, 0.0225f, look.Road);
            Disc(5.6f, 0.0235f, look.NeonB, 0.2f);
            Disc(5.3f, 0.0245f, look.Road.Darkened(0.12f));
            for (int i = 0; i < 5; i++)
            {
                float angle = Mathf.Tau * i / 5f;
                var arm = new Vector3(0, 0.0155f, -1.15f).Rotated(Vector3.Up, angle);
                blocks.Add(new LowPoly.Block(arm, new Vector2(0.95f, 0.02f), new Vector2(0f, 0.02f), 1.9f, look.NeonA, 0.25f, 4, new Vector3(-Mathf.Pi / 2f, angle, 0)));
            }
            blocks.Add(Round(0, 0.0155f, 0, 1.0f, 1.0f, 0.02f, look.NeonA, 0.25f, default, 10));
        }

        private static void Wall(List<LowPoly.Block> blocks, StageLook look, bool low)
        {
            float height = low ? LowWallHeight : WallHeight, z = -ArenaLayout.HalfSize - WallThickness / 2f;
            float length = ArenaLayout.HalfSize + WallThickness - GateHalfWidth, centre = GateHalfWidth + length / 2f;
            foreach (int half in new[] { -1, 1 })
            {
                blocks.Add(Box(centre * half, height / 2f, z, length, height, WallThickness, look.Wall));
                blocks.Add(Box(centre * half, 0.18f, z + 0.04f, length, 0.36f, WallThickness, look.WallDark));
                // A strip of neon along the inside.
                blocks.Add(Box(centre * half, height * 0.72f, z + WallThickness / 2f + 0.03f, length, 0.10f, 0.06f, half < 0 ? look.NeonA : look.NeonB, 0.8f));
                for (int i = 0; i < 20; i++)
                {
                    var cap = look.WallCap(i);
                    blocks.Add(cap with { Position = cap.Position + new Vector3((GateHalfWidth + 0.5f + i) * half, height, z) });
                    if (i % 5 == 2) blocks.Add(Box((GateHalfWidth + 0.5f + i) * half, height / 2f, z, 0.6f, height + 0.1f, WallThickness + 0.24f, look.WallDark));
                }
            }
        }

        private static void Gate(List<LowPoly.Block> blocks, StageLook look, bool low)
        {
            float height = low ? 0.9f : 3.0f, z = -ArenaLayout.HalfSize - WallThickness / 2f;
            // Dark shutters with glowing stripes; the enemies appear in front of them.
            blocks.Add(Box(0, height / 2f, z - 0.1f, GateHalfWidth * 2f, height, 0.3f, Frame));
            for (int i = 0; i < 7; i++)
            {
                blocks.Add(Box(-3f + i, height * 0.48f, z + 0.07f, 0.14f, height * 0.8f, 0.05f, i % 2 == 0 ? look.NeonA : look.NeonB, 0.7f));
            }
            // Backstage: a carpet and rows of lights leading up to the gate.
            blocks.Add(Box(0, -0.06f, z - 6f, 5f, 0.04f, 11f, look.NeonA.Darkened(0.55f)));
            for (int i = 0; i < 6; i++)
            {
                foreach (int half in new[] { -1, 1 }) blocks.Add(Box(2.8f * half, 0.05f, z - 1.4f - 1.8f * i, 0.25f, 0.22f, 0.9f, half < 0 ? look.NeonA : look.NeonB, 0.8f));
            }
            foreach (int half in new[] { -1, 1 })
            {
                blocks.Add(Box((GateHalfWidth + 0.05f) * half, height / 2f + 0.1f, z, 0.7f, height + 0.2f, 1.0f, Frame));
                blocks.Add(Box((GateHalfWidth - 0.1f) * half, height / 2f, z + 0.5f, 0.16f, height, 0.10f, look.NeonA, 1f));
                blocks.Add(Round((GateHalfWidth + 0.05f) * half, height + 0.35f, z, 0.5f, 0.35f, 0.3f, look.NeonB, 1f));
            }
            if (!low)
            {
                blocks.Add(Box(0, height + 0.35f, z, GateHalfWidth * 2f + 0.8f, 0.9f, 0.9f, Frame));
                for (int i = 0; i < 13; i++) // a row of bulbs along the top and bottom of the sign
                {
                    blocks.Add(Box(-3.9f + 0.65f * i, height + 0.84f, z + 0.3f, 0.16f, 0.12f, 0.16f, Bulb, 1f));
                    blocks.Add(Box(-3.9f + 0.65f * i, height - 0.04f, z + 0.46f, 0.12f, 0.10f, 0.10f, Bulb, 1f));
                }
            }
            for (int i = 0; i < 3; i++) // arrows on the ground, pointing in
            {
                foreach (int half in new[] { -1, 1 })
                {
                    blocks.Add(Box(0.62f * half, 0.008f, -ArenaLayout.HalfSize + 1.3f + 1.2f * i, 1.5f, 0.03f, 0.26f, i % 2 == 0 ? look.NeonA : look.NeonB, 0.5f, new Vector3(0, 0.6f * half, 0)));
                }
            }
        }

        private static float RowTop(int row, bool low) => (low ? 0.1f : 1.1f) + row * (low ? 0.3f : RowRise);

        private static void Stands(List<LowPoly.Block> blocks, StageLook look, bool low)
        {
            float length = SideHalfLength - GateHalfWidth - 1f, centre = GateHalfWidth + 1f + length / 2f;
            foreach (int half in new[] { -1, 1 })
            {
                for (int row = 0; row < Rows; row++)
                {
                    float top = RowTop(row, low), z = -FirstRow - RowDepth * row;
                    blocks.Add(Box(centre * half, top / 2f, z, length, top, RowDepth, row % 2 == 0 ? Stand : StandDark));
                    blocks.Add(Box(centre * half, top + 0.02f, z + RowDepth / 2f - 0.06f, length, 0.05f, 0.08f, half < 0 ? look.NeonB : look.NeonA, 0.35f));
                }
                if (low) continue;
                // A big screen over the back row, tipped towards the floor.
                float screenZ = -FirstRow - RowDepth * Rows - 0.6f;
                Vector3 tilt = new(0.35f, 0, 0);
                blocks.Add(Box(centre * half, 5.6f, screenZ, 9f, 3.6f, 0.3f, Frame, 0f, tilt));
                blocks.Add(Box(centre * half, 5.62f, screenZ + 0.14f, 8.5f, 3.1f, 0.12f, look.NeonA.Darkened(0.55f), 0.35f, tilt));
                blocks.Add(Round(centre * half, 5.66f, screenZ + 0.24f, 2.2f, 2.2f, 0.06f, look.NeonB, 0.7f, new Vector3(Mathf.Pi / 2f + 0.35f, 0, 0), 12));
                foreach (int post in new[] { -1, 1 }) blocks.Add(Box(centre * half + 4f * post, 2.4f, screenZ - 0.4f, 0.3f, 4.8f, 0.3f, Steel));
            }
        }

        /// <summary>A lighting tower and a camera crane reaching over the wall, at the left end of each side.</summary>
        private static void Corner(List<LowPoly.Block> blocks, StageLook look, bool low)
        {
            const float at = -ArenaLayout.HalfSize - 2.6f;
            float height = low ? 1.6f : 5.2f;
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                foreach (float z in new[] { -0.7f, 0.7f }) blocks.Add(Box(at + x, height / 2f, at + z, 0.14f, height, 0.14f, Steel));
            }
            for (float y = 0.8f; y < height; y += 1.1f) blocks.Add(Box(at, y, at, 1.5f, 0.08f, 1.5f, Steel));
            blocks.Add(Box(at, height, at, 1.9f, 0.16f, 1.9f, Frame));
            for (int i = 0; i < 3; i++)
            {
                Vector3 aim = new(0.9f, Mathf.Pi / 4f + (i - 1) * 0.5f, 0);
                var spot = new Vector3(at + 0.3f + 0.45f * (i - 1), height + 0.4f, at + 0.3f - 0.45f * (i - 1));
                blocks.Add(new LowPoly.Block(spot, Vector2.One * 0.35f, Vector2.One * 0.55f, 0.5f, Frame, 0f, 8, aim));
                blocks.Add(new LowPoly.Block(spot + Basis.FromEuler(aim) * new Vector3(0, 0.27f, 0), Vector2.One * 0.48f, Vector2.One * 0.48f, 0.06f, i == 1 ? Bulb : i == 0 ? look.NeonA : look.NeonB, 1f, 8, aim));
            }
            if (low) return;

            // The crane stands beside the tower. Its arm hangs over the corner of the arena.
            const float craneX = -17f, baseZ = -ArenaLayout.HalfSize - 1.0f;
            blocks.Add(Box(craneX, 1.4f, baseZ, 0.6f, 2.8f, 0.6f, Camera));
            blocks.Add(Box(craneX, 3.0f, baseZ, 0.9f, 0.4f, 0.9f, look.NeonA, 0.2f));
            blocks.Add(Box(craneX, 3.55f, baseZ + 1.0f, 0.24f, 0.24f, 4.4f, Steel, 0f, new Vector3(-0.12f, 0, 0)));
            blocks.Add(Box(craneX, 3.3f, baseZ - 1.4f, 0.7f, 0.6f, 0.6f, Camera));
            blocks.Add(Box(craneX, 3.65f, baseZ + 3.2f, 0.5f, 0.5f, 0.9f, Camera, 0f, new Vector3(0.5f, 0, 0)));
            blocks.Add(Round(craneX, 3.36f, baseZ + 3.75f, 0.34f, 0.40f, 0.24f, Lens, 0.5f, new Vector3(Mathf.Pi / 2f + 0.5f, 0, 0)));
            blocks.Add(Box(craneX, 3.98f, baseZ + 3.0f, 0.14f, 0.12f, 0.14f, Tally, 1f));
        }

        private static MultiMeshInstance3D Audience(bool low, int seed)
        {
            const float spacing = 0.78f;
            float length = SideHalfLength - GateHalfWidth - 1f;
            int perRow = (int)(length / spacing);
            var random = new System.Random(seed + 5);
            var people = new List<(Transform3D Place, Color Color)>();
            for (int row = 0; row < Rows; row++)
            {
                for (int i = 0; i < perRow * 2; i++)
                {
                    if (random.NextSingle() < 0.08f) continue; // the odd empty seat
                    int half = i < perRow ? -1 : 1;
                    float x = (GateHalfWidth + 1.4f + i % perRow * spacing + random.NextSingle() * 0.2f) * half;
                    var turn = new Basis(Vector3.Up, (random.NextSingle() - 0.5f) * 0.6f).Scaled(Vector3.One * (0.9f + random.NextSingle() * 0.2f));
                    people.Add((new Transform3D(turn, new Vector3(x, RowTop(row, low), -FirstRow - RowDepth * row)), Clothes[random.Next(Clothes.Length)]));
                }
            }
            var crowd = Crowd(people.Count);
            for (int i = 0; i < people.Count; i++)
            {
                crowd.Multimesh.SetInstanceTransform(i, people[i].Place);
                crowd.Multimesh.SetInstanceColor(i, people[i].Color.SrgbToLinear());
            }
            return crowd;
        }

        private static MultiMeshInstance3D Crowd(int count) => new()
        {
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = _fan ??= LowPoly.Merge(new List<LowPoly.Block>
                {
                    Taper(0, 0.35f, 0, new(0.42f, 0.34f), new(0.50f, 0.28f), 0.7f, Colors.White),
                    Taper(0, 0.88f, 0, new(0.24f, 0.24f), new(0.28f, 0.28f), 0.30f, new Color("ffd9b8")),
                    Taper(-0.30f, 0.92f, 0.05f, new(0.12f, 0.12f), new(0.10f, 0.10f), 0.60f, new Color("ffe4cc"), 0f, new Vector3(0, 0, 0.3f)),
                    Taper(0.30f, 0.92f, 0.05f, new(0.12f, 0.12f), new(0.10f, 0.10f), 0.60f, new Color("ffe4cc"), 0f, new Vector3(0, 0, -0.3f))
                }),
                InstanceCount = count
            },
            MaterialOverride = CrowdMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };

        /// <summary>Lettering over a gate.</summary>
        private static Label3D Sign(string text, Color color) => new()
        {
            Text = text,
            FontSize = 96,
            PixelSize = 0.0085f,
            Modulate = color.Lightened(0.35f),
            OutlineModulate = color.Darkened(0.65f),
            OutlineSize = 16,
            Position = new Vector3(0, 3.42f, -ArenaLayout.HalfSize + 0.24f),
            Rotation = new Vector3(-0.25f, 0, 0)
        };
    }

    /// <summary>Coloured spotlights that wander over the arena floor. Painted, not real lamps.</summary>
    public partial class ShowLights : Node3D
    {
        private const int Count = 4;

        public Color ColorA, ColorB;

        private readonly MeshInstance3D[] _pools = new MeshInstance3D[Count];
        private float _clock = GD.Randf() * 60f;

        public override void _Ready()
        {
            for (int i = 0; i < Count; i++)
            {
                _pools[i] = LowPoly.SoftDisc(6f, new Color(i % 2 == 0 ? ColorA : ColorB, 0.22f));
                AddChild(_pools[i]);
            }
            _Process(0);
        }

        public override void _Process(double delta)
        {
            _clock += (float)delta * 0.35f;
            for (int i = 0; i < Count; i++)
            {
                float at = _clock + i * 11f;
                _pools[i].Position = new Vector3(Mathf.Sin(at * 0.9f + i) * 17f, 0.036f + 0.002f * i, Mathf.Sin(at * 0.67f + i * 2f) * 17f);
            }
        }
    }
}
