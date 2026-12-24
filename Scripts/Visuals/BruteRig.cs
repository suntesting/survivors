using Godot;

namespace Survivors
{
    /// <summary>A towering slab of muscle with a small head, huge fists and bony growths along its back.</summary>
    public partial class BruteRig : ZombieRig
    {
        private static readonly Color Flesh = new("6b7a5a"), FleshDark = new("4d5941"), Fist = new("8a5a4a"),
            Rags = new("3c3a44"), Bone = new("d8cfae"), Belt = new("5e4429"), BruteEyes = new("ff7a1f");

        protected override float SizeFactor => 1.5f;
        protected override float AttackSeconds => 0.8f;
        protected override float Hunch => -0.22f;
        protected override float ArmReach => 0.35f;
        protected override float ArmSwing => 0.35f;

        private int _steps;

        protected override void PoseUpperBody(float dt)
        {
            base.PoseUpperBody(dt);
            int steps = Mathf.FloorToInt(Phase / Mathf.Pi - 0.5f); // a foot lands each time the legs are widest apart
            if (steps != _steps && Stride > 0.3f) Sfx.Play(SoundId.HeavyStep, GlobalPosition);
            _steps = steps;
        }

        protected override void BuildBody()
        {
            StepsPerMetre = 1.7f; // long, heavy strides
            BuildLegs(Rags, FleshDark);
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                Part(upper, new Vector3(0, -0.08f, 0), new Vector2(0.22f, 0.24f), new Vector2(0.32f, 0.34f), 0.36f, Flesh);
                Part(lower, new Vector3(0, -0.12f, 0), new Vector2(0.28f, 0.28f), new Vector2(0.20f, 0.22f), 0.32f, FleshDark);
                Part(lower, new Vector3(0, -0.36f, 0), new Vector2(0.27f, 0.29f), new Vector2(0.31f, 0.33f), 0.24f, Fist);
            }
            Part(Torso, new Vector3(0, 0.02f, 0), new Vector2(0.42f, 0.34f), new Vector2(0.48f, 0.38f), 0.16f, Belt);
            Part(Torso, new Vector3(0, 0.30f, 0), new Vector2(0.46f, 0.36f), new Vector2(0.80f, 0.48f), 0.44f, Flesh);
            Part(Torso, new Vector3(0.12f, 0.27f, -0.05f), new Vector2(0.26f, 0.36f), new Vector2(0.30f, 0.44f), 0.36f, Rags);
            for (int i = 0; i < 3; i++)
            {
                float size = 0.15f - 0.03f * i;
                Part(Torso, new Vector3(0, 0.52f - 0.16f * i, 0.24f), new Vector2(size, size + 0.04f), new Vector2(0.03f, 0.03f), 0.22f, Bone);
            }
            Part(Torso, new Vector3(-0.36f, 0.56f, 0.02f), new Vector2(0.13f, 0.13f), new Vector2(0.03f, 0.03f), 0.2f, Bone);
            Part(Torso, new Vector3(0.36f, 0.56f, 0.02f), new Vector2(0.13f, 0.13f), new Vector2(0.03f, 0.03f), 0.2f, Bone);
            Part(Head, new Vector3(0, 0.10f, -0.08f), new Vector2(0.24f, 0.24f), new Vector2(0.18f, 0.20f), 0.20f, Flesh);
            Part(Head, new Vector3(0, 0.04f, -0.17f), new Vector2(0.22f, 0.10f), new Vector2(0.20f, 0.08f), 0.08f, FleshDark);
            Part(Head, new Vector3(-0.05f, 0.13f, -0.185f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.035f, BruteEyes, 1f);
            Part(Head, new Vector3(0.05f, 0.13f, -0.185f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.035f, BruteEyes, 1f);
        }
    }
}
