using Godot;

namespace Survivors
{
    /// <summary>A stiff little robot made of scrap, with an old television for a head.</summary>
    public partial class ScrapbotRig : HumanoidRig
    {
        private static readonly Color[] Paints = { new("c2622d"), new("4f8a8b"), new("b8a23c") };
        private static readonly Color Steel = new("9aa3ab"), SteelDark = new("4e565e"), Screen = new("5ff2ff"), Red = new("ff4a3a");

        protected override float SizeFactor => 1.05f;
        protected override float Hunch => -0.08f;
        protected override float ArmReach => 1.45f;

        protected override void BuildBody()
        {
            StepsPerMetre = 2.8f; // short, busy steps
            Color paint = Paints[GD.Randi() % Paints.Length];
            foreach (var (thigh, shin) in new[] { (ThighL, ShinL), (ThighR, ShinR) })
            {
                Part(thigh, new Vector3(0, -0.18f, 0), new Vector2(0.09f, 0.09f), new Vector2(0.09f, 0.09f), 0.38f, SteelDark);
                Part(shin, new Vector3(0, -0.14f, 0), new Vector2(0.16f, 0.18f), new Vector2(0.12f, 0.14f), 0.30f, paint);
                Part(shin, new Vector3(0, -0.36f, -0.04f), new Vector2(0.20f, 0.32f), new Vector2(0.17f, 0.24f), 0.12f, SteelDark);
            }
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                Part(upper, new Vector3(0, -0.10f, 0), new Vector2(0.09f, 0.09f), new Vector2(0.18f, 0.18f), 0.32f, SteelDark);
                Part(lower, new Vector3(0, -0.12f, 0), new Vector2(0.17f, 0.17f), new Vector2(0.13f, 0.13f), 0.26f, paint);
                foreach (float x in new[] { -0.06f, 0.06f }) Part(lower, new Vector3(x, -0.32f, 0), new Vector2(0.03f, 0.08f), new Vector2(0.05f, 0.10f), 0.16f, Steel);
            }
            Part(Torso, new Vector3(0, 0.02f, 0), new Vector2(0.24f, 0.20f), new Vector2(0.20f, 0.18f), 0.12f, SteelDark);
            Part(Torso, new Vector3(0, 0.27f, 0), new Vector2(0.44f, 0.34f), new Vector2(0.48f, 0.36f), 0.40f, paint);
            Part(Torso, new Vector3(0, 0.29f, -0.18f), new Vector2(0.30f, 0.04f), new Vector2(0.30f, 0.04f), 0.20f, SteelDark);
            Part(Torso, new Vector3(0.08f, 0.31f, -0.20f), new Vector2(0.07f, 0.03f), new Vector2(0.07f, 0.03f), 0.07f, Red, 0.8f);
            Part(Head, new Vector3(0, 0.19f, 0), new Vector2(0.46f, 0.36f), new Vector2(0.46f, 0.36f), 0.34f, Steel);
            Part(Head, new Vector3(0, 0.19f, -0.18f), new Vector2(0.36f, 0.04f), new Vector2(0.36f, 0.04f), 0.24f, Screen, 0.45f);
            Pair(Head, new Vector3(0.08f, 0.21f, -0.205f), new Vector2(0.05f, 0.02f), new Vector2(0.05f, 0.02f), 0.09f, SteelDark);
            Part(Head, new Vector3(0, 0.37f, 0), new Vector2(0.30f, 0.22f), new Vector2(0.26f, 0.18f), 0.04f, paint);
            Pair(Head, new Vector3(0.10f, 0.50f, 0.05f), new Vector2(0.03f, 0.03f), new Vector2(0.02f, 0.02f), 0.28f, SteelDark, tilt: new Vector3(0, 0, -0.45f));
            Pair(Head, new Vector3(0.165f, 0.63f, 0.05f), new Vector2(0.06f, 0.06f), new Vector2(0.06f, 0.06f), 0.06f, Red, 0.8f);
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            // Moves in jerks, like cheap clockwork.
            Head.Rotation = new Vector3(0, 0.35f * Mathf.Round(Mathf.Sin(Clock * 1.3f) * 2f) / 2f, 0);
            Torso.Rotation += new Vector3(0, 0.16f * Mathf.Sign(Mathf.Sin(Phase)) * Stride, 0);
        }
    }

    /// <summary>A low rolling chassis carrying a great flat saw blade. Revs up before it charges.</summary>
    public partial class BuzzsawRig : EnemyRig
    {
        private static readonly Color Body = new("d8402c"), BodyDark = new("7a2219"), Blade = new("d5dbe0"), BladeDark = new("8d969e"),
            Tyre = new("22242a"), Light = new("ffd23a");

        private Node3D _blade, _lamp;
        private float _spin;

        protected override bool HasLimbs => false;
        protected override float ShadowSize => 1.7f;

        protected override void BuildBody()
        {
            Torso.Position = Vector3.Down * HipHeight; // built up from the ground
            Part(Torso, new Vector3(0, 0.30f, 0.05f), new Vector2(0.62f, 0.80f), new Vector2(0.48f, 0.60f), 0.26f, Body);
            Part(Torso, new Vector3(0, 0.30f, -0.38f), new Vector2(0.50f, 0.12f), new Vector2(0.38f, 0.08f), 0.18f, BodyDark);
            Pair(Torso, new Vector3(0.36f, 0.19f, 0.28f), new Vector2(0.38f, 0.38f), new Vector2(0.38f, 0.38f), 0.16f, Tyre, sides: 8, tilt: new Vector3(0, 0, Mathf.Pi / 2f));
            Pair(Torso, new Vector3(0.36f, 0.19f, -0.22f), new Vector2(0.38f, 0.38f), new Vector2(0.38f, 0.38f), 0.16f, Tyre, sides: 8, tilt: new Vector3(0, 0, Mathf.Pi / 2f));
            Pair(Torso, new Vector3(0.12f, 0.33f, -0.44f), new Vector2(0.10f, 0.04f), new Vector2(0.10f, 0.04f), 0.07f, Light, 1f);

            _blade = Joint(Torso, new Vector3(0, 0.52f, -0.08f));
            Round(_blade, Vector3.Zero, Vector2.One * 1.05f, Vector2.One * 1.05f, 0.04f, Blade, sides: 12);
            Round(_blade, new Vector3(0, 0.03f, 0), Vector2.One * 0.55f, Vector2.One * 0.50f, 0.04f, BladeDark);
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.Tau * i / 8f;
                Part(_blade, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.56f, new Vector2(0.24f, 0.18f), new Vector2(0.10f, 0.05f), 0.05f,
                    i % 2 == 0 ? Blade : BladeDark, tilt: new Vector3(0, -angle + 0.5f, 0));
            }
            _lamp = Joint(Torso, new Vector3(0, 0.62f, -0.08f));
            Round(_lamp, Vector3.Zero, Vector2.One * 0.26f, Vector2.One * 0.14f, 0.14f, Body, 0.5f);
        }

        protected override void PoseBody(float dt)
        {
            _spin += dt * (9f + 25f * Mathf.Max(Tell, Air));
            _blade.Rotation = new Vector3(0, _spin, 0);
            float rattle = 0.02f + 0.05f * Tell;
            Torso.Rotation = new Vector3(0.12f * Tell - 0.25f * Strike, 0, rattle * Mathf.Sin(Clock * 40f));
            _lamp.Scale = Vector3.One * (1f + 0.8f * Tell);
        }

        protected override void PoseDeath(float t)
        {
            // Flips onto its back.
            Whole.Rotation = new Vector3(0, 0, Mathf.Pi * t);
            Whole.Position = new Vector3(0, 0.6f * t + 0.8f * Mathf.Sin(Mathf.Pi * t), 0);
        }
    }

    /// <summary>A yellow loading machine on legs, with crushing forks for hands and a cannon on its shoulder.</summary>
    public partial class LoaderRig : HumanoidRig
    {
        private static readonly Color Yellow = new("f0b323"), YellowDark = new("a87412"), Black = new("26272b"), Steel = new("8f979e"),
            Cab = new("ff5a36"), Muzzle = new("ffb03a");

        private Node3D _cannon;
        private int _steps;

        protected override float SizeFactor => 1.5f;
        protected override float AttackSeconds => 0.8f;
        protected override float Hunch => -0.10f;
        protected override float ArmReach => 1.0f;
        protected override float ArmSwing => 0.12f;
        protected override float TellReach => 0.5f;
        protected override float ShadowSize => 1.7f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.8f;
            foreach (var (thigh, shin) in new[] { (ThighL, ShinL), (ThighR, ShinR) })
            {
                Part(thigh, new Vector3(0, -0.17f, 0), new Vector2(0.16f, 0.20f), new Vector2(0.22f, 0.26f), 0.38f, Black);
                Part(shin, new Vector3(0, -0.12f, 0), new Vector2(0.24f, 0.28f), new Vector2(0.18f, 0.20f), 0.28f, Yellow);
                Part(shin, new Vector3(0, -0.35f, -0.03f), new Vector2(0.30f, 0.44f), new Vector2(0.24f, 0.32f), 0.14f, Black);
            }
            UpperArmL.Position = new Vector3(-0.48f, 0.40f, 0);
            UpperArmR.Position = new Vector3(0.48f, 0.40f, 0);
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                Part(upper, new Vector3(0, -0.08f, 0), new Vector2(0.18f, 0.20f), new Vector2(0.28f, 0.32f), 0.34f, Black);
                Part(lower, new Vector3(0, -0.14f, 0), new Vector2(0.28f, 0.30f), new Vector2(0.22f, 0.24f), 0.32f, Yellow);
                foreach (float x in new[] { -0.10f, 0.10f }) Part(lower, new Vector3(x, -0.46f, 0), new Vector2(0.05f, 0.08f), new Vector2(0.08f, 0.18f), 0.36f, Steel);
            }
            Part(Torso, new Vector3(0, 0.0f, 0), new Vector2(0.36f, 0.32f), new Vector2(0.40f, 0.34f), 0.16f, Black);
            Part(Torso, new Vector3(0, 0.32f, 0.02f), new Vector2(0.66f, 0.52f), new Vector2(0.78f, 0.56f), 0.48f, Yellow);
            for (int i = 0; i < 4; i++) // hazard stripes across the front
            {
                Part(Torso, new Vector3(-0.27f + 0.18f * i, 0.16f, -0.265f), new Vector2(0.08f, 0.03f), new Vector2(0.08f, 0.03f), 0.14f, Black, tilt: new Vector3(0, 0, -0.5f));
            }
            Pair(Torso, new Vector3(0.22f, 0.36f, 0.36f), new Vector2(0.20f, 0.18f), new Vector2(0.18f, 0.16f), 0.44f, YellowDark);
            Pair(Torso, new Vector3(0.22f, 0.64f, 0.36f), new Vector2(0.09f, 0.09f), new Vector2(0.09f, 0.09f), 0.16f, Black);
            Part(Head, new Vector3(0, 0.12f, -0.04f), new Vector2(0.42f, 0.38f), new Vector2(0.32f, 0.28f), 0.22f, Cab, 0.35f);
            Part(Head, new Vector3(0, 0.25f, -0.03f), new Vector2(0.40f, 0.36f), new Vector2(0.36f, 0.30f), 0.05f, YellowDark);

            _cannon = Joint(Torso, new Vector3(0.36f, 0.68f, 0));
            Round(_cannon, new Vector3(0, 0, -0.10f), Vector2.One * 0.24f, Vector2.One * 0.20f, 0.62f, Black, tilt: new Vector3(-Mathf.Pi / 2f, 0, 0));
            Round(_cannon, new Vector3(0, 0, -0.42f), Vector2.One * 0.20f, Vector2.One * 0.20f, 0.05f, Muzzle, 0.9f, new Vector3(-Mathf.Pi / 2f, 0, 0));
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            _cannon.Scale = Vector3.One * (1f + 0.45f * Tell);
            Head.Rotation = Vector3.Zero;
            int steps = Mathf.FloorToInt(Phase / Mathf.Pi - 0.5f);
            if (steps != _steps && Stride > 0.3f) Sfx.Play(SoundId.HeavyStep, GlobalPosition, 1.3f);
            _steps = steps;
        }
    }
}
