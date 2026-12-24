using Godot;

namespace Survivors
{
    /// <summary>Fires at the nearest zombie it can see until its time runs out. Tall cover blocks its view.</summary>
    public partial class Turret : Deployable
    {
        private const float BarrelHeight = 0.9f; // same as the player's shots, so it fires over low cover too
        private const float BarrelLength = 0.62f;
        private const float TurnSpeed = 10f;

        private static readonly Color Frame = new("3a4048"), Dark = new("23272c"), Accent = new("e0822f"), Light = new("8fe3ff");

        /// <summary>Set before placing; upgrades change these.</summary>
        public float Seconds = AbilityData.TurretSeconds, ShotInterval = AbilityData.TurretShotInterval;

        private Node3D _head, _barrels;
        private EnemyBase _target;
        private float _untilShot, _recoil;

        /// <summary>For the automated gameplay test.</summary>
        public int ShotsFired { get; private set; }

        protected override float LifetimeSeconds => Seconds;

        protected override void Build()
        {
            AddChild(LowPoly.BlobShadow(1.5f));
            Joint(this, Vector3.Zero,
                Block(0, 0.06f, 0, new(0.9f, 0.9f), new(0.7f, 0.7f), 0.12f, Dark),
                Block(0, 0.38f, 0, new(0.34f, 0.34f), new(0.22f, 0.22f), 0.55f, Frame),
                Block(0.38f, 0.12f, 0.38f, new(0.2f, 0.2f), new(0.12f, 0.12f), 0.16f, Accent),
                Block(-0.38f, 0.12f, 0.38f, new(0.2f, 0.2f), new(0.12f, 0.12f), 0.16f, Accent),
                Block(0.38f, 0.12f, -0.38f, new(0.2f, 0.2f), new(0.12f, 0.12f), 0.16f, Accent),
                Block(-0.38f, 0.12f, -0.38f, new(0.2f, 0.2f), new(0.12f, 0.12f), 0.16f, Accent));
            _head = Joint(this, new Vector3(0, BarrelHeight, 0),
                Block(0, 0, 0.05f, new(0.44f, 0.56f), new(0.34f, 0.42f), 0.34f, Frame),
                Block(0, 0.19f, 0.12f, new(0.22f, 0.24f), new(0.16f, 0.16f), 0.08f, Accent),
                Block(0, 0.06f, -0.24f, new(0.16f, 0.05f), new(0.16f, 0.05f), 0.08f, Light, 0.8f),
                Block(0.27f, -0.02f, 0.08f, new(0.12f, 0.3f), new(0.12f, 0.26f), 0.24f, Dark));
            _barrels = Joint(_head, Vector3.Zero,
                Block(-0.09f, -0.04f, -0.42f, new(0.07f, 0.4f), new(0.07f, 0.4f), 0.07f, Dark),
                Block(0.09f, -0.04f, -0.42f, new(0.07f, 0.4f), new(0.07f, 0.4f), 0.07f, Dark));
        }

        protected override void Work(float dt)
        {
            _untilShot -= dt;
            _recoil = Mathf.MoveToward(_recoil, 0f, dt * 8f);
            _barrels.Position = new Vector3(0, 0, 0.12f * _recoil);

            if (!CanHit(_target)) _target = FindTarget();
            if (_target == null)
            {
                _head.RotateY(dt * 0.8f); // look around
                return;
            }

            Vector3 toTarget = _target.GlobalPosition - GlobalPosition;
            float facing = Mathf.Atan2(-toTarget.X, -toTarget.Z);
            _head.Rotation = new Vector3(0, Mathf.LerpAngle(_head.Rotation.Y, facing, Mathf.Min(1f, dt * TurnSpeed)), 0);
            bool onTarget = Mathf.Abs(Mathf.AngleDifference(_head.Rotation.Y, facing)) < 0.12f;
            if (onTarget && _untilShot <= 0f) Fire(new Vector3(toTarget.X, 0, toTarget.Z).Normalized());
        }

        private void Fire(Vector3 direction)
        {
            _untilShot = ShotInterval;
            _recoil = 1f;
            ShotsFired++;

            var arena = GetParent<Node3D>();
            Vector3 muzzle = GlobalPosition + Vector3.Up * BarrelHeight;
            var shot = new Projectile { Direction = direction, Damage = AbilityData.TurretDamage * Power, Power = Power };
            arena.AddChild(shot);
            shot.GlobalPosition = muzzle + direction * 0.3f; // inside the barrel, so adjacent zombies still get hit
            Effects.MuzzleFlash(arena, muzzle + direction * BarrelLength);
            Sfx.Play(SoundId.TurretShot, muzzle);
        }

        private EnemyBase FindTarget()
        {
            EnemyBase nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var enemy in EnemyBase.Within(this, GlobalPosition, AbilityData.TurretRange))
            {
                float distance = enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition);
                if (distance >= nearestDistance || !CanHit(enemy)) continue;
                nearest = enemy;
                nearestDistance = distance;
            }
            return nearest;
        }

        private bool CanHit(EnemyBase enemy)
        {
            if (!IsInstanceValid(enemy) || enemy.IsQueuedForDeletion()) return false;
            if (enemy.GlobalPosition.DistanceTo(GlobalPosition) > AbilityData.TurretRange) return false;
            Vector3 up = Vector3.Up * BarrelHeight;
            var ray = PhysicsRayQueryParameters3D.Create(GlobalPosition + up, enemy.GlobalPosition + up, 1);
            return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
        }
    }
}
