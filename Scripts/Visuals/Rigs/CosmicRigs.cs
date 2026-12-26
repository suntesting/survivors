using Godot;

namespace Survivors
{
    /// <summary>A big fish that has grown legs to run on and arms to grab with.</summary>
    public partial class FishManRig : HumanoidRig
    {
        private static readonly Color[] Scales = { new("f08a3c"), new("38b6b0"), new("d8506a") };
        private static readonly Color Belly = new("f6e3b8"), Leg = new("e8b99a"), Eye = new("fdfdf2"), Pupil = new("14181f"), Lips = new("c43a52");

        private Node3D _tail;

        protected override float SizeFactor => 1.12f;
        protected override float Hunch => -0.05f;
        protected override float ArmReach => 1.35f;
        protected override float ArmSwing => 0.5f;
        protected override float ShadowSize => 1.5f;

        protected override void BuildBody()
        {
            StepsPerMetre = 2.6f;
            Color scale = Scales[GD.Randi() % Scales.Length], fin = scale.Darkened(0.35f);
            BuildLegs(Leg, Leg.Darkened(0.2f));
            BuildArms(Leg, Leg, fin);
            UpperArmL.Position = new Vector3(-0.30f, 0.22f, -0.12f);
            UpperArmR.Position = new Vector3(0.30f, 0.22f, -0.12f);

            // The fish lies level on top of the legs, nose first.
            Vector3 along = new(-Mathf.Pi / 2f, 0, 0);
            Round(Torso, new Vector3(0, 0.26f, -0.30f), new Vector2(0.56f, 0.62f), new Vector2(0.34f, 0.36f), 0.34f, scale, tilt: along);
            Round(Torso, new Vector3(0, 0.26f, 0.04f), new Vector2(0.50f, 0.56f), new Vector2(0.56f, 0.62f), 0.34f, scale, tilt: along);
            Round(Torso, new Vector3(0, 0.27f, 0.40f), new Vector2(0.16f, 0.22f), new Vector2(0.50f, 0.56f), 0.38f, scale, tilt: along);
            Part(Torso, new Vector3(0, 0.02f, -0.12f), new Vector2(0.26f, 0.60f), new Vector2(0.36f, 0.72f), 0.12f, Belly);
            Part(Torso, new Vector3(0, 0.66f, 0.06f), new Vector2(0.06f, 0.56f), new Vector2(0.04f, 0.24f), 0.26f, fin, tilt: new Vector3(0.25f, 0, 0));
            Round(Torso, new Vector3(0, 0.22f, -0.49f), new Vector2(0.30f, 0.26f), new Vector2(0.22f, 0.18f), 0.08f, Lips, tilt: along);
            Round(Torso, new Vector3(0, 0.22f, -0.535f), new Vector2(0.14f, 0.10f), new Vector2(0.14f, 0.10f), 0.02f, Pupil, tilt: along);
            Pair(Torso, new Vector3(0.22f, 0.48f, -0.30f), Vector2.One * 0.20f, Vector2.One * 0.24f, 0.18f, Eye, 0.15f, 8, new Vector3(-0.5f, 0, -0.7f));
            Pair(Torso, new Vector3(0.29f, 0.55f, -0.34f), Vector2.One * 0.12f, Vector2.One * 0.10f, 0.05f, Pupil, 0f, 8, new Vector3(-0.5f, 0, -0.7f));

            _tail = Joint(Torso, new Vector3(0, 0.28f, 0.56f));
            Part(_tail, new Vector3(0, 0.16f, 0.16f), new Vector2(0.05f, 0.16f), new Vector2(0.04f, 0.26f), 0.36f, fin, tilt: new Vector3(0.7f, 0, 0));
            Part(_tail, new Vector3(0, -0.12f, 0.16f), new Vector2(0.04f, 0.26f), new Vector2(0.05f, 0.16f), 0.30f, fin, tilt: new Vector3(-0.7f, 0, 0));
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            Torso.Rotation += new Vector3(0.3f * Attack * (1f - Attack), 0.14f * Mathf.Sin(Phase) * Stride, 0);
            _tail.Rotation = new Vector3(0, 0.6f * Mathf.Sin(Clock * 7f), 0);
        }
    }

    /// <summary>An electric eel swimming through the air in long curves, jaws first.</summary>
    public partial class EelRig : EnemyRig
    {
        private const int Segments = 7;
        private const float SegmentLength = 0.27f;
        private static readonly Color Skin = new("3b4fc4"), SkinDark = new("25307c"), Spark = new("f8ff5a"), Tooth = new("fbf6dc"), Gum = new("c8324f");

        private readonly Node3D[] _segments = new Node3D[Segments];
        private Node3D _jaw;

        protected override bool HasLimbs => false;
        protected override float SizeFactor => 1.05f;
        protected override float ShadowSize => 1.5f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.6f;
            Vector3 along = new(-Mathf.Pi / 2f, 0, 0);
            Head.Position = new Vector3(0, 0, -0.62f);
            Part(Head, new Vector3(0, 0.08f, -0.14f), new Vector2(0.32f, 0.52f), new Vector2(0.24f, 0.34f), 0.18f, Skin);
            Part(Head, new Vector3(0, 0.20f, 0.02f), new Vector2(0.05f, 0.34f), new Vector2(0.03f, 0.12f), 0.16f, Spark, 0.6f);
            Pair(Head, new Vector3(0.13f, 0.15f, -0.14f), new Vector2(0.08f, 0.10f), new Vector2(0.06f, 0.08f), 0.08f, Spark, 1f);
            for (int i = 0; i < 3; i++) Pair(Head, new Vector3(0.11f, -0.04f, -0.36f + 0.11f * i), new Vector2(0.01f, 0.01f), new Vector2(0.05f, 0.05f), 0.11f, Tooth);
            _jaw = Joint(Head, new Vector3(0, -0.03f, 0.06f));
            Part(_jaw, new Vector3(0, -0.06f, -0.20f), new Vector2(0.20f, 0.36f), new Vector2(0.28f, 0.46f), 0.08f, SkinDark);
            Part(_jaw, new Vector3(0, -0.01f, -0.20f), new Vector2(0.20f, 0.38f), new Vector2(0.20f, 0.38f), 0.03f, Gum);

            Node3D parent = Torso;
            for (int i = 0; i < Segments; i++)
            {
                // Each hangs off the one before, so that a bend travels down the whole body.
                float size = 0.34f - 0.035f * i, next = size - 0.035f;
                _segments[i] = Joint(parent, new Vector3(0, 0, i == 0 ? -0.62f : SegmentLength));
                Round(_segments[i], new Vector3(0, 0, SegmentLength / 2f), new Vector2(next, next * 1.1f), new Vector2(size, size * 1.1f), SegmentLength + 0.04f, i % 2 == 0 ? Skin : SkinDark, tilt: along);
                Part(_segments[i], new Vector3(0, size * 0.55f, SegmentLength / 2f), new Vector2(0.05f, 0.20f), new Vector2(0.02f, 0.10f), 0.10f, Spark, 0.7f);
                parent = _segments[i];
            }
            Part(parent, new Vector3(0, 0, SegmentLength + 0.14f), new Vector2(0.03f, 0.10f), new Vector2(0.03f, 0.30f), 0.34f, Spark, 0.5f);
        }

        protected override void PoseBody(float dt)
        {
            // Coils up before striking, then shoots out straight.
            float bend = Mathf.Lerp(0.42f, 0.75f, Tell) * (1f - 0.85f * Air);
            float wave = Clock * 5f + Phase;
            for (int i = 0; i < Segments; i++)
            {
                _segments[i].Rotation = new Vector3(0, i == 0 ? 0f : bend * Mathf.Sin(wave - i * 0.85f), 0);
            }
            float gape = Mathf.Max(Strike, Mathf.Max(Air, Tell * 0.7f));
            _jaw.Rotation = new Vector3(-0.12f - 0.7f * gape, 0, 0);
            Head.Rotation = new Vector3(0.25f * gape, 0.18f * Mathf.Sin(wave), 0);
            Torso.Position = new Vector3(0, -0.15f + 0.08f * Mathf.Sin(Clock * 2.4f) - 0.2f * Tell, 0.45f * Tell - 0.35f * Strike);
            Torso.Rotation = new Vector3(0, -0.15f * Mathf.Sin(wave), 0);
        }

        protected override void PoseDeath(float t)
        {
            Whole.Rotation = new Vector3(0, 0, 2.9f * t);
            Whole.Position = new Vector3(0, 0.75f * t * t, 0);
        }
    }

    /// <summary>A mound of something with one great eye and six writhing tentacles.</summary>
    public partial class TentacleHorrorRig : EnemyRig
    {
        private const int Arms = 6, Joints = 3;
        private const float JointLength = 0.42f;
        private static readonly Color Flesh = new("7a3f9e"), FleshDark = new("4c2470"), Sucker = new("f09ac8"), Eye = new("f7f2d0"),
            Iris = new("3fe0a0"), Pupil = new("120a1c"), Tooth = new("f4ead0");

        private readonly Node3D[,] _arms = new Node3D[Arms, Joints];
        private Node3D _iris;

        protected override bool HasLimbs => false;
        protected override float SizeFactor => 1.4f;
        protected override float AttackSeconds => 0.8f;
        protected override float ShadowSize => 2.3f;

        protected override void BuildBody()
        {
            StepsPerMetre = 2.2f;
            Torso.Position = Vector3.Down * HipHeight;
            Round(Torso, new Vector3(0, 0.28f, 0), Vector2.One * 0.98f, Vector2.One * 0.90f, 0.50f, FleshDark, sides: 10);
            Round(Torso, new Vector3(0, 0.74f, 0), Vector2.One * 0.90f, Vector2.One * 1.02f, 0.42f, Flesh, sides: 10);
            Round(Torso, new Vector3(0, 1.10f, 0.03f), Vector2.One * 1.02f, Vector2.One * 0.62f, 0.32f, Flesh, sides: 10);
            Round(Torso, new Vector3(0, 1.33f, 0.05f), Vector2.One * 0.62f, Vector2.One * 0.24f, 0.16f, FleshDark, sides: 10);
            for (int i = 0; i < 5; i++) // teeth in a wide mouth under the eye
            {
                Part(Torso, new Vector3(-0.24f + 0.12f * i, 0.52f, -0.46f), new Vector2(0.02f, 0.02f), new Vector2(0.09f, 0.06f), 0.16f, Tooth);
            }
            Pair(Torso, new Vector3(0.36f, 1.16f, -0.14f), Vector2.One * 0.16f, Vector2.One * 0.12f, 0.12f, Iris, 0.8f, 6, new Vector3(-0.3f, 0, -0.9f));

            // Tilted back so that the eye looks up at the camera as well as ahead.
            Vector3 facing = new(-1.0f, 0, 0);
            Head.Position = new Vector3(0, 1.04f, -0.42f);
            Round(Head, Vector3.Zero, Vector2.One * 0.60f, Vector2.One * 0.44f, 0.18f, Eye, 0.25f, facing, 10);
            _iris = Joint(Head, new Vector3(0, 0.05f, -0.08f));
            Round(_iris, Vector3.Zero, Vector2.One * 0.30f, Vector2.One * 0.26f, 0.06f, Iris, 0.9f, facing);
            Part(_iris, new Vector3(0, 0.02f, -0.03f), new Vector2(0.06f, 0.20f), new Vector2(0.06f, 0.20f), 0.05f, Pupil, tilt: facing);

            for (int arm = 0; arm < Arms; arm++)
            {
                float angle = Mathf.Tau * (arm + 0.5f) / Arms;
                var root = Joint(Torso, new Vector3(Mathf.Cos(angle) * 0.40f, 0.30f, Mathf.Sin(angle) * 0.40f));
                root.Rotation = new Vector3(0, -angle, 0); // its x axis now points outwards
                Node3D parent = root;
                for (int i = 0; i < Joints; i++)
                {
                    float size = 0.30f - 0.08f * i, next = i == Joints - 1 ? 0.04f : size - 0.08f;
                    _arms[arm, i] = parent = Joint(parent, new Vector3(i == 0 ? 0f : JointLength, 0, 0));
                    Round(parent, new Vector3(JointLength / 2f, 0, 0), Vector2.One * size, Vector2.One * next, JointLength + 0.05f, i % 2 == 0 ? Flesh : FleshDark,
                        tilt: new Vector3(0, 0, -Mathf.Pi / 2f), sides: 6);
                    Part(parent, new Vector3(JointLength / 2f, size * 0.42f, 0), Vector2.One * size * 0.5f, Vector2.One * size * 0.35f, 0.06f, Sucker, 0.15f);
                }
            }
        }

        protected override void PoseBody(float dt)
        {
            float rise = Mathf.Max(Tell, Strike);
            for (int arm = 0; arm < Arms; arm++)
            {
                float wave = Clock * 2.6f + Phase * 0.6f + arm * 1.9f;
                // Along the ground with the tips curling; all raised to strike or cast.
                _arms[arm, 0].Rotation = new Vector3(0, 0.30f * Mathf.Sin(wave * 0.7f), -0.25f + 0.22f * Mathf.Sin(wave) + 1.1f * rise);
                _arms[arm, 1].Rotation = new Vector3(0, 0.45f * Mathf.Sin(wave - 0.8f), 0.10f + 0.28f * Mathf.Sin(wave - 0.9f) + 0.3f * rise);
                _arms[arm, 2].Rotation = new Vector3(0, 0.60f * Mathf.Sin(wave - 1.6f), 0.55f + 0.40f * Mathf.Sin(wave - 1.8f) - 0.3f * rise);
            }
            float breathe = 1f + 0.04f * Mathf.Sin(Clock * 2f);
            Torso.Rotation = new Vector3(-0.3f * Strike, 0, 0.05f * Mathf.Sin(Phase) * Stride);
            Torso.Scale = new Vector3(breathe, 2f - breathe, breathe);
            _iris.Position = new Vector3(0.07f * Mathf.Sin(Clock * 1.1f), 0.05f, -0.08f);
            _iris.Scale = Vector3.One * (1f + 0.5f * Tell);
        }

        protected override void PoseDeath(float t)
        {
            // Collapses into itself.
            Whole.Position = Vector3.Zero;
            Whole.Scale = new Vector3(1f + 0.35f * t, Mathf.Max(0.15f, 1f - 0.85f * t), 1f + 0.35f * t);
        }
    }
}
