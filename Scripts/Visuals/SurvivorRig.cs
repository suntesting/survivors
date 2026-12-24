using Godot;

namespace Survivors
{
    /// <summary>The player: blue jacket, armour vest, helmet, orange pack and a rifle held in both hands.</summary>
    public partial class SurvivorRig : CharacterRig
    {
        private static readonly Color Jacket = new("2f6fb5"), Vest = new("28323d"), Trousers = new("3b4350"),
            Boots = new("1d1f24"), Skin = new("d9a47c"), Helmet = new("37506b"), Pack = new("e0822f"),
            Gun = new("24272c"), GunAccent = new("d8a13a"), Visor = new("8fe3ff");

        private static readonly Vector3 GunRest = new(0.09f, 0.17f, -0.38f);

        private Node3D _gun, _muzzle;
        private float _recoil;

        /// <summary>World position of the gun's tip.</summary>
        public Vector3 MuzzlePosition => _muzzle.GlobalPosition;

        public void PlayShoot() => _recoil = 1f;

        protected override void Build()
        {
            BuildLegs(Trousers, Boots);
            BuildArms(Jacket, Jacket, Boots);
            Part(Torso, new Vector3(0, 0.04f, 0), new Vector2(0.34f, 0.24f), new Vector2(0.36f, 0.25f), 0.14f, Trousers);
            Part(Torso, new Vector3(0, 0.29f, 0), new Vector2(0.36f, 0.25f), new Vector2(0.50f, 0.29f), 0.38f, Jacket);
            Part(Torso, new Vector3(0, 0.28f, -0.02f), new Vector2(0.34f, 0.30f), new Vector2(0.38f, 0.34f), 0.30f, Vest);
            Part(Torso, new Vector3(0, 0.29f, 0.22f), new Vector2(0.30f, 0.17f), new Vector2(0.26f, 0.13f), 0.34f, Pack);
            Part(Head, new Vector3(0, 0.10f, 0), new Vector2(0.18f, 0.20f), new Vector2(0.23f, 0.24f), 0.22f, Skin);
            Part(Head, new Vector3(0, 0.22f, 0.01f), new Vector2(0.29f, 0.32f), new Vector2(0.19f, 0.21f), 0.15f, Helmet);
            Part(Head, new Vector3(0, 0.13f, -0.12f), new Vector2(0.20f, 0.04f), new Vector2(0.21f, 0.05f), 0.06f, Visor, 0.6f);

            _gun = Joint(Torso, GunRest);
            Part(_gun, Vector3.Zero, new Vector2(0.07f, 0.36f), new Vector2(0.07f, 0.34f), 0.10f, Gun);
            Part(_gun, new Vector3(0, 0.01f, -0.28f), new Vector2(0.04f, 0.24f), new Vector2(0.04f, 0.24f), 0.04f, Gun);
            Part(_gun, new Vector3(0, -0.10f, -0.05f), new Vector2(0.05f, 0.08f), new Vector2(0.05f, 0.08f), 0.14f, GunAccent);
            Part(_gun, new Vector3(0, 0.07f, 0.02f), new Vector2(0.03f, 0.12f), new Vector2(0.03f, 0.10f), 0.04f, GunAccent);
            _muzzle = Joint(_gun, new Vector3(0, 0.01f, -0.42f));
        }

        protected override void PoseUpperBody(float dt)
        {
            _recoil = Mathf.MoveToward(_recoil, 0f, dt * 7f);
            float breath = Mathf.Sin(Clock * 2.2f) * 0.012f;

            Torso.Rotation = new Vector3(-0.08f + 0.07f * _recoil, Mathf.Sin(Phase) * 0.06f * Stride, 0);
            Head.Rotation = new Vector3(0.05f - breath, 0, 0);
            _gun.Position = GunRest + new Vector3(0, breath + Mathf.Abs(Mathf.Sin(Phase)) * 0.02f * Stride, 0.11f * _recoil);
            _gun.Rotation = new Vector3(0.08f + 0.18f * _recoil, 0, 0);

            Reach(UpperArmR, ForearmR, _gun.Position + new Vector3(0.02f, -0.03f, 0.10f), new Vector3(0.7f, -1f, 0.4f));
            Reach(UpperArmL, ForearmL, _gun.Position + new Vector3(-0.04f, -0.03f, -0.10f), new Vector3(-0.6f, -1f, 0.2f));
        }

        /// <summary>Two-bone reach: bends the elbow towards bendHint so the hand lands on target (torso space).</summary>
        private static void Reach(Node3D upper, Node3D lower, Vector3 target, Vector3 bendHint)
        {
            const float handLength = 0.28f;
            Vector3 toTarget = target - upper.Position;
            float distance = Mathf.Clamp(toTarget.Length(), 0.05f, ArmLength + handLength - 0.01f);
            Vector3 axis = toTarget.Normalized();

            float along = (ArmLength * ArmLength - handLength * handLength + distance * distance) / (2f * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0f, ArmLength * ArmLength - along * along));
            Vector3 bend = (bendHint - axis * bendHint.Dot(axis)).Normalized();
            Vector3 elbow = axis * along + bend * outward;

            var upperTurn = new Quaternion(Vector3.Down, elbow.Normalized());
            var lowerTurn = new Quaternion(Vector3.Down, (axis * distance - elbow).Normalized());
            upper.Quaternion = upperTurn;
            lower.Quaternion = upperTurn.Inverse() * lowerTurn;
        }
    }
}
