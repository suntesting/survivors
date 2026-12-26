using Godot;

namespace Survivors
{
    /// <summary>A shambling zombie: hunched, arms out, glowing eyes, with random clothes, size and gait.</summary>
    public partial class ZombieRig : HumanoidRig
    {
        private static readonly Color Skin = new("7f9e5f"), SkinDark = new("5f7a48"), Hair = new("2a2622"),
            Boots = new("2b2522"), Eyes = new("ffb52e"), Mouth = new("3a1414");
        private static readonly Color[] Shirts = { new("7a3b35"), new("5b4a6e"), new("6b6250"), new("3f5a5a"), new("80603a") };
        private static readonly Color[] TrouserColors = { new("38352f"), new("2f3a48"), new("4a3d30") };

        protected override void BuildBody()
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
    }
}
