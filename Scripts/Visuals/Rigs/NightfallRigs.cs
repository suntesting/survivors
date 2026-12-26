using Godot;

namespace Survivors
{
    /// <summary>A pale count in evening dress, gliding along with claws out and a red-lined cape billowing behind.</summary>
    public partial class VampireRig : HumanoidRig
    {
        private static readonly Color Skin = new("e3dcea"), Suit = new("2b2436"), Shirt = new("f4eef6"), Cape = new("8e1230"),
            CapeDark = new("3d1024"), Hair = new("17131f"), Eyes = new("ff3b3b"), Gold = new("e0b04a");

        private Node3D _cape;

        protected override float SizeFactor => 1.08f;
        protected override float Hunch => -0.12f;
        protected override float ArmReach => 1.25f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.6f; // more of a glide than a walk
            BuildLegs(Suit, Hair);
            BuildArms(Suit, Suit, Skin);
            Part(Torso, new Vector3(0, 0.23f, 0), new Vector2(0.32f, 0.22f), new Vector2(0.46f, 0.26f), 0.48f, Suit);
            Part(Torso, new Vector3(0, 0.30f, -0.12f), new Vector2(0.08f, 0.04f), new Vector2(0.22f, 0.04f), 0.30f, Shirt);
            Part(Torso, new Vector3(0, 0.40f, -0.15f), new Vector2(0.06f, 0.04f), new Vector2(0.06f, 0.04f), 0.06f, Gold, 0.4f);
            // A stand-up collar framing the face.
            Pair(Torso, new Vector3(0.19f, 0.56f, 0.06f), new Vector2(0.06f, 0.24f), new Vector2(0.05f, 0.34f), 0.30f, Cape, tilt: new Vector3(0, 0, -0.35f));
            Part(Torso, new Vector3(0, 0.54f, 0.19f), new Vector2(0.34f, 0.05f), new Vector2(0.50f, 0.05f), 0.30f, Cape);

            _cape = Joint(Torso, new Vector3(0, 0.46f, 0.15f));
            Part(_cape, new Vector3(0, -0.52f, 0.05f), new Vector2(1.05f, 0.08f), new Vector2(0.48f, 0.08f), 1.06f, CapeDark);
            Pair(_cape, new Vector3(0.40f, -0.56f, -0.06f), new Vector2(0.20f, 0.10f), new Vector2(0.06f, 0.06f), 0.98f, Cape, tilt: new Vector3(0, 0, 0.20f));

            Part(Head, new Vector3(0, 0.12f, 0), new Vector2(0.15f, 0.18f), new Vector2(0.25f, 0.25f), 0.27f, Skin);
            Part(Head, new Vector3(0, 0.26f, 0.03f), new Vector2(0.28f, 0.27f), new Vector2(0.20f, 0.20f), 0.08f, Hair);
            Part(Head, new Vector3(0, 0.21f, -0.12f), new Vector2(0.02f, 0.03f), new Vector2(0.14f, 0.03f), 0.08f, Hair); // widow's peak
            Pair(Head, new Vector3(0.06f, 0.14f, -0.12f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.04f, Eyes, 1f);
            Pair(Head, new Vector3(0.03f, 0.02f, -0.10f), new Vector2(0.005f, 0.01f), new Vector2(0.025f, 0.02f), 0.05f, Shirt);
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            _cape.Rotation = new Vector3(-0.12f - 0.55f * Stride + 0.10f * Mathf.Sin(Clock * 5f), 0, 0.05f * Mathf.Sin(Clock * 3.1f));
        }
    }

    /// <summary>A huge wolf that runs on all fours and rears up to strike or pounce.</summary>
    public partial class WerewolfRig : HumanoidRig
    {
        private static readonly Color Fur = new("7d6650"), FurDark = new("4f3d30"), FurLight = new("b59a78"), Claw = new("e8dfc8"),
            Nose = new("1d1715"), Eyes = new("ffd21f"), Rags = new("3f5f86");

        private Node3D _tail;
        private float _upright;

        protected override float SizeFactor => 1.15f;
        protected override float Hunch => Mathf.Lerp(-1.30f, -0.45f, _upright);
        protected override float ArmReach => Mathf.Lerp(1.35f, 0.9f, _upright);
        protected override float ArmSwing => 0.9f;
        protected override float TellReach => Mathf.Lerp(0.6f, 2.5f, Air); // crouched, then claws first

        protected override void BuildBody()
        {
            StepsPerMetre = 1.5f;
            BuildLegs(Rags, FurDark);
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                lower.Position = new Vector3(0, -0.36f, 0);
                Part(upper, new Vector3(0, -0.16f, 0), new Vector2(0.14f, 0.15f), new Vector2(0.24f, 0.24f), 0.42f, Fur);
                Part(lower, new Vector3(0, -0.17f, 0), new Vector2(0.16f, 0.16f), new Vector2(0.13f, 0.14f), 0.38f, FurDark);
                Part(lower, new Vector3(0, -0.40f, -0.04f), new Vector2(0.18f, 0.24f), new Vector2(0.16f, 0.16f), 0.12f, FurDark);
                for (int i = -1; i <= 1; i++)
                {
                    Part(lower, new Vector3(i * 0.06f, -0.45f, -0.17f), new Vector2(0.01f, 0.01f), new Vector2(0.04f, 0.04f), 0.10f, Claw, tilt: new Vector3(0.9f, 0, 0));
                }
            }
            Part(Torso, new Vector3(0, 0.05f, 0), new Vector2(0.30f, 0.26f), new Vector2(0.32f, 0.28f), 0.20f, FurDark);
            Part(Torso, new Vector3(0, 0.33f, 0), new Vector2(0.32f, 0.28f), new Vector2(0.60f, 0.40f), 0.44f, Fur);
            Part(Torso, new Vector3(0, 0.44f, 0.18f), new Vector2(0.18f, 0.08f), new Vector2(0.36f, 0.16f), 0.40f, FurDark); // mane
            Part(Torso, new Vector3(0, 0.30f, -0.16f), new Vector2(0.18f, 0.08f), new Vector2(0.32f, 0.08f), 0.36f, FurLight);
            Part(Head, new Vector3(0, 0.10f, -0.04f), new Vector2(0.24f, 0.28f), new Vector2(0.28f, 0.28f), 0.26f, Fur);
            Part(Head, new Vector3(0, 0.05f, -0.28f), new Vector2(0.15f, 0.28f), new Vector2(0.13f, 0.24f), 0.13f, FurLight);
            Part(Head, new Vector3(0, 0.11f, -0.41f), new Vector2(0.08f, 0.06f), new Vector2(0.06f, 0.05f), 0.06f, Nose);
            Pair(Head, new Vector3(0.10f, 0.30f, 0.02f), new Vector2(0.11f, 0.07f), new Vector2(0.01f, 0.02f), 0.22f, FurDark, tilt: new Vector3(0, 0, -0.2f));
            Pair(Head, new Vector3(0.075f, 0.17f, -0.185f), new Vector2(0.06f, 0.03f), new Vector2(0.05f, 0.03f), 0.05f, Eyes, 1f);

            _tail = Joint(Torso, new Vector3(0, 0.0f, 0.12f));
            Part(_tail, new Vector3(0, -0.02f, 0.28f), new Vector2(0.10f, 0.10f), new Vector2(0.20f, 0.20f), 0.55f, Fur, tilt: new Vector3(1.35f, 0, 0));
        }

        protected override void PoseBody(float dt)
        {
            // On all fours at a run; up on two legs to slash, or when standing still.
            float rise = Mathf.Max(Strike, Mathf.Max(1f - Stride, Air * 0.6f)) * (1f - Tell);
            _upright = Mathf.MoveToward(_upright, rise, dt * 5f);
            base.PoseBody(dt);
            _tail.Rotation = new Vector3(-Hunch + 0.15f, 0.35f * Mathf.Sin(Clock * 6f), 0);
        }
    }

    /// <summary>A towering vampire lord with great bat wings and horns.</summary>
    public partial class ElderVampireRig : HumanoidRig
    {
        private static readonly Color Skin = new("a79ab8"), SkinDark = new("7a6c90"), Robe = new("6b0f2a"), RobeDark = new("3a0a1c"),
            Wing = new("4a2a5e"), WingBone = new("a79ab8"), Horn = new("e4d6b0"), Eyes = new("ff2f4f"), Gold = new("e8b84a");

        private Node3D _wingL, _wingR;

        protected override float SizeFactor => 1.45f;
        protected override float AttackSeconds => 0.8f;
        protected override float Hunch => -0.18f;
        protected override float ArmReach => 0.9f;
        protected override float ShadowSize => 1.8f;

        protected override void BuildBody()
        {
            StepsPerMetre = 1.3f;
            BuildLegs(RobeDark, SkinDark);
            BuildArms(Robe, Skin, SkinDark);
            foreach (var hand in new[] { ForearmL, ForearmR })
            {
                for (int i = -1; i <= 1; i++) Part(hand, new Vector3(i * 0.045f, -0.40f, -0.02f), new Vector2(0.01f, 0.01f), new Vector2(0.035f, 0.035f), 0.16f, Horn);
            }
            Part(Torso, new Vector3(0, -0.22f, 0.02f), new Vector2(0.62f, 0.56f), new Vector2(0.36f, 0.28f), 0.60f, RobeDark); // robe skirt
            Part(Torso, new Vector3(0, 0.27f, 0), new Vector2(0.36f, 0.28f), new Vector2(0.66f, 0.34f), 0.46f, Robe);
            Part(Torso, new Vector3(0, 0.30f, -0.17f), new Vector2(0.10f, 0.04f), new Vector2(0.30f, 0.05f), 0.36f, SkinDark);
            Part(Torso, new Vector3(0, 0.04f, 0), new Vector2(0.42f, 0.34f), new Vector2(0.42f, 0.34f), 0.07f, Gold);
            Pair(Torso, new Vector3(0.33f, 0.52f, 0), new Vector2(0.24f, 0.30f), new Vector2(0.10f, 0.16f), 0.14f, Gold);

            Part(Head, new Vector3(0, 0.13f, -0.02f), new Vector2(0.16f, 0.20f), new Vector2(0.26f, 0.26f), 0.28f, Skin);
            Pair(Head, new Vector3(0.17f, 0.17f, 0.02f), new Vector2(0.08f, 0.05f), new Vector2(0.01f, 0.02f), 0.20f, Skin, tilt: new Vector3(0, 0, -0.9f));
            Pair(Head, new Vector3(0.11f, 0.35f, 0.02f), new Vector2(0.08f, 0.09f), new Vector2(0.02f, 0.02f), 0.28f, Horn, tilt: new Vector3(0.3f, 0, -0.35f));
            Pair(Head, new Vector3(0.065f, 0.15f, -0.15f), new Vector2(0.07f, 0.03f), new Vector2(0.06f, 0.03f), 0.05f, Eyes, 1f);

            (_wingL, _wingR) = (Joint(Torso, new Vector3(-0.14f, 0.46f, 0.18f)), Joint(Torso, new Vector3(0.14f, 0.46f, 0.18f)));
            foreach (var (wing, side) in new[] { (_wingL, -1f), (_wingR, 1f) })
            {
                Part(wing, new Vector3(0.42f * side, 0.10f, 0), new Vector2(0.09f, 0.09f), new Vector2(0.06f, 0.06f), 0.90f, WingBone, tilt: new Vector3(0, 0, -1.35f * side));
                // Three panels of skin, shorter towards the tip, make a scalloped edge.
                for (int i = 0; i < 3; i++)
                {
                    float height = 0.72f - 0.14f * i;
                    Part(wing, new Vector3((0.17f + 0.27f * i) * side, 0.06f + 0.06f * i - height / 2f, 0.01f), new Vector2(0.15f, 0.03f), new Vector2(0.29f, 0.04f), height, Wing);
                }
            }
        }

        protected override void PoseBody(float dt)
        {
            base.PoseBody(dt);
            float flap = 0.25f * Mathf.Sin(Clock * 2.6f) + 0.5f * Mathf.Max(Tell, Strike);
            // Swept back and tilted up, so that the wings spread out seen from above.
            _wingL.Rotation = new Vector3(0.75f, 0.35f - flap, 0);
            _wingR.Rotation = new Vector3(0.75f, -0.35f + flap, 0);
        }
    }
}
