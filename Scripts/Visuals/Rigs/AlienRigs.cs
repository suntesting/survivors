using Godot;

namespace Survivors
{
    /// <summary>A small green alien with an enormous head and a ray gun it can hardly carry.</summary>
    public partial class LittleGreenManRig : HumanoidRig
    {
        private static readonly Color Skin = new("6fe04a"), SkinDark = new("47a332"), Suit = new("c9d3de"), SuitDark = new("7d8a9a"),
            Eyes = new("10141c"), Shine = new("d8fff0"), Gun = new("e23f6a"), Ray = new("ff5af0");

        private Node3D _muzzle;

        protected override float SizeFactor => 1.02f;
        protected override float Hunch => -0.06f;
        protected override float ArmReach => 1.05f;
        protected override float TellReach => 1.5f;

        protected override void BuildBody()
        {
            StepsPerMetre = 2.9f; // scurries
            BuildLegs(Suit, SuitDark);
            BuildArms(Suit, Suit, SkinDark);
            Part(Torso, new Vector3(0, 0.20f, 0), new Vector2(0.34f, 0.26f), new Vector2(0.36f, 0.24f), 0.44f, Suit);
            Part(Torso, new Vector3(0, 0.08f, 0), new Vector2(0.37f, 0.29f), new Vector2(0.37f, 0.29f), 0.07f, Gun);
            Round(Head, new Vector3(0, 0.10f, -0.02f), new Vector2(0.22f, 0.24f), new Vector2(0.56f, 0.52f), 0.24f, Skin);
            Round(Head, new Vector3(0, 0.33f, 0), new Vector2(0.56f, 0.52f), new Vector2(0.34f, 0.32f), 0.22f, Skin);
            Pair(Head, new Vector3(0.13f, 0.19f, -0.235f), new Vector2(0.10f, 0.05f), new Vector2(0.17f, 0.07f), 0.20f, Eyes, tilt: new Vector3(-0.2f, -0.3f, -0.45f));
            Pair(Head, new Vector3(0.15f, 0.25f, -0.275f), new Vector2(0.04f, 0.02f), new Vector2(0.04f, 0.02f), 0.04f, Shine, 0.8f);
            Pair(Head, new Vector3(0.13f, 0.52f, 0), new Vector2(0.03f, 0.03f), new Vector2(0.03f, 0.03f), 0.24f, SkinDark, tilt: new Vector3(0, 0, -0.4f));
            Pair(Head, new Vector3(0.18f, 0.65f, 0), Vector2.One * 0.09f, Vector2.One * 0.09f, 0.09f, Ray, 0.7f, sides: 6);

            Part(ForearmR, new Vector3(0, -0.36f, -0.02f), new Vector2(0.10f, 0.14f), new Vector2(0.14f, 0.20f), 0.24f, Gun);
            Round(ForearmR, new Vector3(0, -0.52f, -0.02f), Vector2.One * 0.16f, Vector2.One * 0.07f, 0.12f, SuitDark);
            _muzzle = Joint(ForearmR, new Vector3(0, -0.60f, -0.02f));
            Round(_muzzle, Vector3.Zero, Vector2.One * 0.10f, Vector2.One * 0.10f, 0.08f, Ray, 1f);
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            _muzzle.Scale = Vector3.One * (1f + 2.2f * Tell);
            Head.Rotation += new Vector3(0, 0, 0.12f * Mathf.Sin(Phase) * Stride); // top-heavy
        }
    }

    /// <summary>A little flying saucer with its pilot under glass. Spins up before it jumps through space.</summary>
    public partial class SaucerRig : EnemyRig
    {
        private static readonly Color Hull = new("b9c4d2"), HullDark = new("6f7c90"), Glass = new("7fe8ff"), Pilot = new("6fe04a"),
            LampA = new("ffd23a"), LampB = new("ff4fa8"), Beam = new("7dff8a");
        private static readonly Color Eyes = new("10141c");

        private Node3D _ring;
        private float _spin;

        protected override bool HasLimbs => false;
        protected override float ShadowSize => 1.9f;

        protected override void BuildBody()
        {
            Round(Torso, new Vector3(0, -0.10f, 0), Vector2.One * 0.55f, Vector2.One * 1.45f, 0.18f, HullDark, sides: 12);
            Round(Torso, new Vector3(0, 0.07f, 0), Vector2.One * 1.45f, Vector2.One * 0.70f, 0.16f, Hull, sides: 12);
            Round(Torso, new Vector3(0, -0.22f, 0), Vector2.One * 0.30f, Vector2.One * 0.50f, 0.08f, Beam, 1f);
            // The pilot sits in an open bubble: a rim of glass behind and below.
            Round(Torso, new Vector3(0, 0.18f, 0), Vector2.One * 0.68f, Vector2.One * 0.60f, 0.10f, Glass, 0.25f);
            Round(Torso, new Vector3(0, 0.29f, 0), Vector2.One * 0.20f, Vector2.One * 0.42f, 0.16f, Pilot);
            Round(Torso, new Vector3(0, 0.43f, 0), Vector2.One * 0.42f, Vector2.One * 0.24f, 0.14f, Pilot);
            Pair(Torso, new Vector3(0.09f, 0.34f, -0.18f), new Vector2(0.08f, 0.05f), new Vector2(0.12f, 0.05f), 0.13f, Eyes, tilt: new Vector3(0, 0, -0.4f));
            _ring = Joint(Torso, new Vector3(0, 0.03f, 0));
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.Tau * i / 8f;
                Part(_ring, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.64f, Vector2.One * 0.13f, Vector2.One * 0.10f, 0.10f,
                    i % 2 == 0 ? LampA : LampB, 1f, tilt: new Vector3(0, -angle, 0));
            }
            var glow = LowPoly.SoftDisc(1.5f, new Color(Beam, 0.35f));
            glow.Position = new Vector3(0, 0.05f, 0);
            Whole.AddChild(glow);
        }

        protected override void PoseBody(float dt)
        {
            _spin += dt * (2.5f + 16f * Tell);
            _ring.Rotation = new Vector3(0, _spin, 0);
            Torso.Position = new Vector3(0, 0.12f + 0.09f * Mathf.Sin(Clock * 3f), -0.3f * Strike);
            Torso.Rotation = new Vector3(-0.24f * Stride - 0.3f * Strike, 0, 0.12f * Mathf.Sin(Clock * 2.1f));
        }

        protected override void PoseDeath(float t)
        {
            // Spins out of control and digs one edge into the ground.
            Whole.Rotation = new Vector3(0.45f * t, 7f * t, 0);
            Whole.Position = new Vector3(0, -0.55f * t * t, 0);
        }
    }

    /// <summary>A war machine striding on three long legs, with a glowing eye that charges up its heat ray.</summary>
    public partial class TripodRig : EnemyRig
    {
        private static readonly Color Metal = new("7f8fa6"), MetalDark = new("46536a"), Trim = new("5ff08a"), Eye = new("ff4f8f"), Foot = new("2f3a4c");

        private const float Height = 1.75f;
        private readonly Node3D[] _legs = new Node3D[3], _knees = new Node3D[3];
        private Node3D _eye;
        private int _steps;

        protected override bool HasLimbs => false;
        protected override float SizeFactor => 1.15f;
        protected override float AttackSeconds => 0.8f;
        protected override float ShadowSize => 2.2f;

        protected override void BuildBody()
        {
            StepsPerMetre = 2f;
            Round(Torso, new Vector3(0, -0.12f, 0), new Vector2(0.55f, 0.55f), new Vector2(1.05f, 1.10f), 0.22f, MetalDark, sides: 10);
            Round(Torso, new Vector3(0, 0.12f, 0), new Vector2(1.05f, 1.10f), new Vector2(0.80f, 0.86f), 0.26f, Metal, sides: 10);
            Round(Torso, new Vector3(0, 0.33f, 0.04f), new Vector2(0.80f, 0.86f), new Vector2(0.34f, 0.36f), 0.18f, Metal, sides: 10);
            Round(Torso, new Vector3(0, 0.01f, 0), new Vector2(1.12f, 1.17f), new Vector2(1.12f, 1.17f), 0.05f, Trim, 0.7f, sides: 10);
            Part(Torso, new Vector3(0, 0.40f, 0.12f), new Vector2(0.10f, 0.46f), new Vector2(0.03f, 0.24f), 0.24f, Trim, 0.4f); // fin
            _eye = Joint(Torso, new Vector3(0, 0.14f, -0.46f));
            Round(_eye, Vector3.Zero, Vector2.One * 0.38f, Vector2.One * 0.30f, 0.14f, Eye, 1f, new Vector3(-1.2f, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                // One leg behind and two in front, each bowed out at the knee.
                float angle = Mathf.Pi / 2f + Mathf.Tau * i / 3f;
                var hip = Joint(Torso, new Vector3(Mathf.Cos(angle) * 0.36f, -0.12f, Mathf.Sin(angle) * 0.36f));
                hip.Rotation = new Vector3(0, -angle, 0); // its x axis now points outwards
                _legs[i] = Joint(hip, Vector3.Zero);
                Part(_legs[i], new Vector3(0.22f, 0.12f, 0), new Vector2(0.13f, 0.13f), new Vector2(0.17f, 0.17f), 0.56f, MetalDark, tilt: new Vector3(0, 0, -1.05f));
                _knees[i] = Joint(_legs[i], new Vector3(0.46f, 0.26f, 0));
                Round(_knees[i], Vector3.Zero, Vector2.One * 0.22f, Vector2.One * 0.22f, 0.20f, Trim, 0.35f);
                Part(_knees[i], new Vector3(0.09f, -0.88f, 0), new Vector2(0.08f, 0.08f), new Vector2(0.15f, 0.15f), 1.74f, Metal, tilt: new Vector3(0, 0, 0.10f));
                Round(_knees[i], new Vector3(0.18f, -1.80f, 0), Vector2.One * 0.34f, Vector2.One * 0.18f, 0.12f, Foot);
            }
        }

        protected override void PoseBody(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                float phase = Phase + Mathf.Tau * i / 3f;
                float raise = Mathf.Max(0f, Mathf.Sin(phase)) * Stride;
                _legs[i].Rotation = new Vector3(0, 0.22f * Mathf.Cos(phase) * Stride, 0.30f * raise);
                _knees[i].Rotation = new Vector3(0, 0, 0.12f * raise);
            }
            Torso.Position = new Vector3(0, Height - HipHeight + 0.04f * Mathf.Sin(Clock * 1.5f), 0);
            Torso.Rotation = new Vector3(0.14f * Tell - 0.45f * Strike, 0, 0.05f * Mathf.Sin(Phase) * Stride);
            _eye.Scale = Vector3.One * (1f + 0.7f * Tell);
            int steps = Mathf.FloorToInt(Phase * 3f / Mathf.Tau);
            if (steps != _steps && Stride > 0.3f) Sfx.Play(SoundId.HeavyStep, GlobalPosition, 1.5f);
            _steps = steps;
        }

        protected override void PoseDeath(float t)
        {
            // The legs splay out and the body drops between them.
            for (int i = 0; i < 3; i++)
            {
                _legs[i].Rotation = new Vector3(0, 0, 0.35f * t);
                _knees[i].Rotation = new Vector3(0, 0, 0.95f * t);
            }
            Whole.Rotation = new Vector3(0.2f * t, 0, 0);
            Whole.Position = new Vector3(0, -1.45f * t * t, 0);
        }
    }
}
