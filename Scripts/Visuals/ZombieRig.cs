using Godot;

namespace Survivors
{
    /// <summary>A shambling zombie: hunched, arms out, glowing eyes, with random clothes, size and gait.</summary>
    public partial class ZombieRig : CharacterRig
    {
        private static readonly Color Skin = new("7f9e5f"), SkinDark = new("5f7a48"), Hair = new("2a2622"),
            Boots = new("2b2522"), Eyes = new("ffb52e"), Mouth = new("3a1414");
        private static readonly Color[] Shirts = { new("7a3b35"), new("5b4a6e"), new("6b6250"), new("3f5a5a"), new("80603a") };
        private static readonly Color[] TrouserColors = { new("38352f"), new("2f3a48"), new("4a3d30") };

        // What makes each kind of zombie move differently.
        protected virtual float SizeFactor => 1f;
        protected virtual float AttackSeconds => 0.5f;
        protected virtual float Hunch => -0.32f;
        protected virtual float ArmReach => 1.6f;
        protected virtual float ArmSwing => 0f;

        private float _attackTime = -1f;
        private float _lopsided;

        public static ZombieRig Create(StageId stage, EnemyKind kind) => kind switch
        {
            EnemyKind.Runner => new RunnerRig(),
            EnemyKind.Brute => new BruteRig(),
            _ => new ZombieRig()
        };

        public void PlayAttack() => _attackTime = 0f;

        public override void ResetPose()
        {
            base.ResetPose();
            _attackTime = -1f;
        }

        protected override void Build()
        {
            UpdateInterval = 1f / 30f;
            Scale = Vector3.One * SizeFactor * (float)GD.RandRange(0.92, 1.08);
            Clock = GD.Randf() * 10f;
            Phase = GD.Randf() * Mathf.Tau;
            _lopsided = (float)GD.RandRange(-0.25, 0.25);
            BuildBody();
        }

        protected virtual void BuildBody()
        {
            Color shirt = Shirts[GD.Randi() % Shirts.Length];
            BuildLegs(TrouserColors[GD.Randi() % TrouserColors.Length], Boots);
            BuildArms(shirt, Skin, SkinDark);
            Part(Torso, new Vector3(0, 0.05f, 0), new Vector2(0.30f, 0.22f), new Vector2(0.32f, 0.23f), 0.16f, SkinDark);
            Part(Torso, new Vector3(0, 0.29f, 0), new Vector2(0.38f, 0.27f), new Vector2(0.48f, 0.27f), 0.36f, shirt);
            Part(Head, new Vector3(0, 0.12f, 0), new Vector2(0.18f, 0.20f), new Vector2(0.27f, 0.27f), 0.26f, Skin);
            Part(Head, new Vector3(0.02f, 0.26f, 0.02f), new Vector2(0.27f, 0.26f), new Vector2(0.18f, 0.16f), 0.06f, Hair);
            Part(Head, new Vector3(-0.06f, 0.15f, -0.125f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.04f, Eyes, 1f);
            Part(Head, new Vector3(0.06f, 0.15f, -0.125f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.04f, Eyes, 1f);
            Part(Head, new Vector3(0, 0.05f, -0.105f), new Vector2(0.10f, 0.03f), new Vector2(0.12f, 0.03f), 0.05f, Mouth);
        }

        protected override void PoseUpperBody(float dt)
        {
            float sway = Mathf.Sin(Clock * 1.7f);
            float reach = ArmReach, lunge = 0f;
            if (_attackTime >= 0f)
            {
                // Wind the arms up over the first 35%, then slam them down.
                _attackTime += dt;
                float t = Mathf.Min(_attackTime / AttackSeconds, 1f);
                float windUp = Mathf.SmoothStep(0f, 0.35f, t);
                float slam = Mathf.SmoothStep(0.35f, 0.6f, t);
                float recover = Mathf.SmoothStep(0.7f, 1f, t);
                // From wherever the arms rest, up overhead, then down in front.
                float pose = Mathf.Lerp(Mathf.Lerp(ArmReach, 2.7f, windUp), 0.8f, slam);
                reach = Mathf.Lerp(pose, ArmReach, recover);
                lunge = (0.2f * windUp - 0.6f * slam) * (1f - recover);
                if (t >= 1f) _attackTime = -1f;
            }

            Torso.Rotation = new Vector3(Hunch + lunge, _lopsided * 0.5f, 0.10f * Mathf.Sin(Phase) * Stride + 0.03f * sway);
            Head.Rotation = new Vector3(-Hunch * 0.88f, 0, _lopsided + 0.08f * sway);
            float swing = Mathf.Sin(Phase) * ArmSwing * Stride;
            UpperArmL.Rotation = new Vector3(reach + _lopsided + 0.08f * sway - swing, 0, 0.12f);
            UpperArmR.Rotation = new Vector3(reach - _lopsided - 0.08f * sway + swing, 0, -0.12f);
            ForearmL.Rotation = new Vector3(0.25f + 0.10f * sway, 0, 0);
            ForearmR.Rotation = new Vector3(0.25f - 0.10f * sway, 0, 0);
        }
    }
}
