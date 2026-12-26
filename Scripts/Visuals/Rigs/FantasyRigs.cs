using Godot;

namespace Survivors
{
    /// <summary>A wobbling blob that squashes and hops along. Small ones are what's left of a bigger one.</summary>
    public partial class SlimeRig : EnemyRig
    {
        private static readonly Color[] Jellies = { new("4fd35a"), new("3fb8e8"), new("f06ac0") };
        private static readonly Color White = new("f6fbf4"), Pupil = new("1c2430"), Mouth = new("3a2440");

        /// <summary>Set before adding to the scene, so that a split slime's halves match it.</summary>
        public int Jelly = (int)(GD.Randi() % 3);

        protected override bool HasLimbs => false;
        protected override float SizeFactor => 1.15f;
        protected override float ShadowSize => 1.4f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.9f;
            Torso.Position = Vector3.Down * HipHeight;
            Color jelly = Jellies[Jelly], dark = jelly.Darkened(0.28f), light = jelly.Lightened(0.35f);
            Round(Torso, new Vector3(0, 0.08f, 0), Vector2.One * 1.16f, Vector2.One * 1.22f, 0.16f, dark, sides: 10);
            Round(Torso, new Vector3(0, 0.34f, 0), Vector2.One * 1.22f, Vector2.One * 0.98f, 0.36f, jelly, 0.08f, sides: 10);
            Round(Torso, new Vector3(0, 0.64f, 0), Vector2.One * 0.98f, Vector2.One * 0.46f, 0.24f, jelly, 0.12f, sides: 10);
            Round(Torso, new Vector3(0, 0.79f, 0), Vector2.One * 0.46f, Vector2.One * 0.16f, 0.07f, light, 0.1f, sides: 10);
            Part(Torso, new Vector3(-0.24f, 0.66f, 0.16f), new Vector2(0.18f, 0.12f), new Vector2(0.14f, 0.09f), 0.08f, White, 0.3f, tilt: new Vector3(0.6f, 0, 0.6f)); // shine
            Pair(Torso, new Vector3(0.19f, 0.56f, -0.40f), new Vector2(0.22f, 0.12f), new Vector2(0.18f, 0.12f), 0.26f, White, 0.15f, tilt: new Vector3(0.45f, 0, 0));
            Pair(Torso, new Vector3(0.17f, 0.56f, -0.47f), new Vector2(0.10f, 0.05f), new Vector2(0.10f, 0.05f), 0.14f, Pupil, tilt: new Vector3(0.45f, 0, 0));
            Part(Torso, new Vector3(0, 0.32f, -0.55f), new Vector2(0.22f, 0.08f), new Vector2(0.30f, 0.08f), 0.10f, Mouth);
        }

        protected override void PoseBody(float dt)
        {
            // One hop per cycle: squash on landing, stretch on the way up.
            float hop = Mathf.Max(0f, Mathf.Sin(Phase)) * Stride;
            float squash = Mathf.Max(0f, -Mathf.Sin(Phase)) * Stride;
            float wobble = 0.05f * Mathf.Sin(Clock * 5f);
            float tall = 1f + 0.28f * hop - 0.32f * squash + wobble + 0.35f * Strike;
            Torso.Rotation = new Vector3(-0.35f * Strike - 0.12f * hop, 0, 0);
            float wide = 1f / Mathf.Sqrt(tall);
            Torso.Scale = new Vector3(wide, tall, wide);
            Torso.Position = new Vector3(0, -HipHeight + 0.42f * hop, -0.3f * Strike);
        }

        protected override void PoseDeath(float t)
        {
            // Splats into a puddle.
            Whole.Position = Vector3.Zero;
            Whole.Scale = new Vector3(1f + 0.7f * t, Mathf.Max(0.06f, 1f - t), 1f + 0.7f * t);
        }
    }

    /// <summary>Half eagle, half lion, flying low with beating wings.</summary>
    public partial class GryphonRig : EnemyRig
    {
        private static readonly Color Coat = new("c98a3a"), CoatDark = new("8f5a24"), Feather = new("f3ead6"), Wing = new("a8652a"),
            WingTip = new("f0dcae"), Beak = new("ffc02e"), Eyes = new("e02a1a");

        private readonly Node3D[] _wings = new Node3D[2], _tips = new Node3D[2], _legs = new Node3D[4];
        private Node3D _tail;

        protected override bool HasLimbs => false;
        protected override float SizeFactor => 1.05f;
        protected override float ShadowSize => 2.0f;

        protected override void BuildBody()
        {
            Vector3 along = new(-Mathf.Pi / 2f, 0, 0); // lying down: the top of a part points forward
            Round(Torso, new Vector3(0, 0, 0.18f), new Vector2(0.32f, 0.34f), new Vector2(0.40f, 0.42f), 0.60f, Coat, tilt: along);
            Round(Torso, new Vector3(0, 0.03f, -0.26f), new Vector2(0.46f, 0.48f), new Vector2(0.34f, 0.36f), 0.34f, Feather, tilt: along);
            Head.Position = new Vector3(0, 0.18f, -0.46f);
            Part(Head, new Vector3(0, 0.06f, 0), new Vector2(0.24f, 0.30f), new Vector2(0.22f, 0.24f), 0.26f, Feather);
            Part(Head, new Vector3(0, 0.22f, 0.10f), new Vector2(0.12f, 0.20f), new Vector2(0.03f, 0.08f), 0.14f, Feather);
            Part(Head, new Vector3(0, 0.04f, -0.24f), new Vector2(0.07f, 0.14f), new Vector2(0.14f, 0.24f), 0.14f, Beak);
            Pair(Head, new Vector3(0.115f, 0.11f, -0.08f), new Vector2(0.03f, 0.07f), new Vector2(0.03f, 0.06f), 0.06f, Eyes, 0.8f);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _wings[i] = Joint(Torso, new Vector3(0.17f * side, 0.16f, -0.12f));
                Part(_wings[i], new Vector3(0.30f * side, 0, 0.06f), new Vector2(0.62f, 0.52f), new Vector2(0.60f, 0.46f), 0.06f, Wing);
                _tips[i] = Joint(_wings[i], new Vector3(0.60f * side, 0, 0));
                Part(_tips[i], new Vector3(0.18f * side, 0, 0.08f), new Vector2(0.38f, 0.46f), new Vector2(0.36f, 0.42f), 0.05f, Wing);
                for (int f = 0; f < 3; f++) // splayed feathers
                {
                    Part(_tips[i], new Vector3(0.46f * side, -0.01f, -0.06f + 0.15f * f), new Vector2(0.34f, 0.11f), new Vector2(0.32f, 0.09f), 0.04f, WingTip,
                        tilt: new Vector3(0, -0.28f * f * side, 0));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                _legs[i] = Joint(Torso, new Vector3(i % 2 == 0 ? -0.13f : 0.13f, -0.12f, front ? -0.26f : 0.36f));
                Part(_legs[i], new Vector3(0, -0.17f, 0), new Vector2(0.08f, 0.09f), new Vector2(0.13f, 0.16f), 0.34f, front ? Beak : CoatDark);
                Part(_legs[i], new Vector3(0, -0.36f, -0.04f), new Vector2(0.13f, 0.20f), new Vector2(0.10f, 0.12f), 0.07f, front ? Beak : CoatDark);
            }
            _tail = Joint(Torso, new Vector3(0, 0.05f, 0.46f));
            Part(_tail, new Vector3(0, 0, 0.24f), new Vector2(0.05f, 0.05f), new Vector2(0.06f, 0.06f), 0.50f, Coat, tilt: along);
            Part(_tail, new Vector3(0, 0, 0.52f), new Vector2(0.06f, 0.06f), new Vector2(0.17f, 0.15f), 0.18f, CoatDark, tilt: along);
        }

        protected override void PoseBody(float dt)
        {
            // Wings held high before a swoop, then swept back through it.
            float beat = Mathf.Sin(Clock * 9f);
            float lift = Mathf.Lerp(Mathf.Lerp(0.55f * beat, 1.0f + 0.1f * beat, Tell), -0.15f, Air);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _wings[i].Rotation = new Vector3(0, -0.5f * Air * side, (lift + 0.1f) * side);
                _tips[i].Rotation = new Vector3(0, -0.4f * Air * side, 0.6f * Mathf.Sin(Clock * 9f - 0.9f) * (1f - Air) * side);
            }
            for (int i = 0; i < 4; i++)
            {
                float reach = i < 2 ? Mathf.Max(Air, Strike) : 0f;
                _legs[i].Rotation = new Vector3(-0.5f + 1.7f * reach + 0.12f * Mathf.Sin(Clock * 4f + i), 0, 0);
            }
            Torso.Position = new Vector3(0, 0.05f - 0.07f * beat - 0.35f * Tell, -0.25f * Strike);
            Torso.Rotation = new Vector3(-0.12f * Stride + 0.25f * Tell - 0.3f * Air + 0.4f * Strike, 0, 0.06f * Mathf.Sin(Clock * 2f));
            Head.Rotation = new Vector3(-0.5f * Strike, 0.15f * Mathf.Sin(Clock * 1.7f), 0);
            _tail.Rotation = new Vector3(0.15f, 0.4f * Mathf.Sin(Clock * 3f), 0);
        }

        protected override void PoseDeath(float t)
        {
            Whole.Rotation = new Vector3(0, 0, 2.6f * t);
            Whole.Position = new Vector3(0, Mathf.Lerp(0f, 0.95f, t) * t, 0); // rolling over about the ground, so raised to lie on its back
        }
    }

    /// <summary>A lumbering blue troll with a mossy back, a great nose and a tree trunk for a club.</summary>
    public partial class TrollRig : HumanoidRig
    {
        private static readonly Color Skin = new("5f8fa8"), SkinDark = new("41677f"), Nose = new("d98a7a"), Moss = new("6fae3a"), Loincloth = new("7a4f2c"),
            Wood = new("8a5c34"), WoodDark = new("5c3a20"), Tusk = new("f2e6c4"), Eyes = new("ffe14a"), Spike = new("c9ced4");

        private int _steps;

        protected override float SizeFactor => 1.55f;
        protected override float AttackSeconds => 0.8f;
        protected override float Hunch => -0.30f;
        protected override float ArmReach => 0.55f;
        protected override float ArmSwing => 0.4f;
        protected override float ShadowSize => 1.7f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.6f;
            BuildLegs(Skin, SkinDark);
            UpperArmL.Position = new Vector3(-0.40f, 0.42f, 0);
            UpperArmR.Position = new Vector3(0.40f, 0.42f, 0);
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                Part(upper, new Vector3(0, -0.10f, 0), new Vector2(0.19f, 0.20f), new Vector2(0.27f, 0.28f), 0.36f, Skin);
                Part(lower, new Vector3(0, -0.14f, 0), new Vector2(0.24f, 0.25f), new Vector2(0.18f, 0.19f), 0.34f, SkinDark);
                Part(lower, new Vector3(0, -0.37f, 0), new Vector2(0.22f, 0.24f), new Vector2(0.26f, 0.27f), 0.18f, Skin);
            }
            // The club points forward out of the fist.
            Round(ForearmR, new Vector3(0, -0.38f, -0.44f), new Vector2(0.14f, 0.14f), new Vector2(0.38f, 0.38f), 1.05f, Wood, tilt: new Vector3(-Mathf.Pi / 2f, 0, 0));
            Round(ForearmR, new Vector3(0, -0.38f, -0.98f), new Vector2(0.36f, 0.36f), new Vector2(0.28f, 0.28f), 0.08f, WoodDark, tilt: new Vector3(-Mathf.Pi / 2f, 0, 0));
            Part(ForearmR, new Vector3(0, -0.16f, -0.80f), new Vector2(0.09f, 0.09f), new Vector2(0.01f, 0.01f), 0.14f, Spike);
            foreach (float x in new[] { -1f, 1f }) Part(ForearmR, new Vector3(0.21f * x, -0.36f, -0.74f), new Vector2(0.09f, 0.09f), new Vector2(0.01f, 0.01f), 0.14f, Spike, tilt: new Vector3(0, 0, -1.57f * x));

            Part(Torso, new Vector3(0, -0.08f, 0), new Vector2(0.56f, 0.46f), new Vector2(0.50f, 0.42f), 0.26f, Loincloth);
            Round(Torso, new Vector3(0, 0.18f, -0.03f), new Vector2(0.60f, 0.54f), new Vector2(0.72f, 0.56f), 0.30f, Skin);
            Round(Torso, new Vector3(0, 0.44f, 0), new Vector2(0.72f, 0.54f), new Vector2(0.52f, 0.36f), 0.22f, Skin);
            Part(Torso, new Vector3(0, 0.48f, 0.16f), new Vector2(0.60f, 0.26f), new Vector2(0.36f, 0.20f), 0.20f, Moss, tilt: new Vector3(0.4f, 0, 0));
            Head.Position = new Vector3(0, 0.50f, -0.16f);
            Part(Head, new Vector3(0, 0.12f, -0.02f), new Vector2(0.32f, 0.28f), new Vector2(0.24f, 0.24f), 0.26f, Skin);
            Part(Head, new Vector3(0, 0.27f, 0.02f), new Vector2(0.26f, 0.26f), new Vector2(0.10f, 0.10f), 0.14f, Moss);
            Round(Head, new Vector3(0, 0.09f, -0.22f), new Vector2(0.17f, 0.20f), new Vector2(0.10f, 0.12f), 0.16f, Nose);
            Pair(Head, new Vector3(0.23f, 0.15f, 0), new Vector2(0.10f, 0.06f), new Vector2(0.02f, 0.03f), 0.22f, Skin, tilt: new Vector3(0, 0, -1.1f));
            Pair(Head, new Vector3(0.09f, 0.19f, -0.15f), new Vector2(0.06f, 0.04f), new Vector2(0.06f, 0.04f), 0.05f, Eyes, 0.9f);
            Pair(Head, new Vector3(0.11f, 0.04f, -0.18f), new Vector2(0.05f, 0.05f), new Vector2(0.01f, 0.01f), 0.14f, Tusk);
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            int steps = Mathf.FloorToInt(Phase / Mathf.Pi - 0.5f);
            if (steps != _steps && Stride > 0.3f) Sfx.Play(SoundId.HeavyStep, GlobalPosition, 0.85f);
            _steps = steps;
        }
    }
}
