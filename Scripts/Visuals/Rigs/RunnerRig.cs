using Godot;

namespace Survivors
{
    /// <summary>A gaunt, pale zombie in a red hood that sprints bent double, arms trailing behind.</summary>
    public partial class RunnerRig : HumanoidRig
    {
        private static readonly Color Pale = new("b9c4a4"), PaleDark = new("8f9b7c"), Hood = new("a8322c"),
            HoodDark = new("7c2522"), Shorts = new("2b2f3a"), RedEyes = new("ff5a3c");

        protected override float Hunch => -0.62f;
        protected override float ArmReach => -0.55f + 1.6f * (1f - Stride); // reaches out only when standing still
        protected override float ArmSwing => 0.7f;

        protected override void BuildBody()
        {
            BuildLegs(Shorts, PaleDark);
            BuildArms(Hood, Pale, PaleDark);
            Part(Torso, new Vector3(0, 0.05f, 0), new Vector2(0.24f, 0.18f), new Vector2(0.26f, 0.19f), 0.16f, PaleDark);
            Part(Torso, new Vector3(0, 0.29f, 0), new Vector2(0.28f, 0.20f), new Vector2(0.42f, 0.24f), 0.36f, Hood);
            Part(Head, new Vector3(0, 0.11f, -0.02f), new Vector2(0.15f, 0.19f), new Vector2(0.21f, 0.23f), 0.22f, Pale);
            Part(Head, new Vector3(0, 0.15f, 0.05f), new Vector2(0.27f, 0.22f), new Vector2(0.22f, 0.18f), 0.28f, HoodDark);
            Part(Head, new Vector3(0, 0.27f, -0.02f), new Vector2(0.26f, 0.26f), new Vector2(0.14f, 0.16f), 0.06f, Hood);
            Part(Head, new Vector3(-0.05f, 0.14f, -0.135f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.035f, RedEyes, 1f);
            Part(Head, new Vector3(0.05f, 0.14f, -0.135f), new Vector2(0.05f, 0.03f), new Vector2(0.05f, 0.03f), 0.035f, RedEyes, 1f);
        }
    }
}
