using Godot;

namespace Survivors
{
    /// <summary>
    /// Core player movement + combat controller (GDD sections 3-4):
    /// WASD movement, spacebar dodge/roll with a cooldown and brief invulnerability
    /// window, manual mouse aim, and left-click to fire.
    ///
    /// Built entirely in code (no separate .tscn) for the alpha: it constructs its
    /// own mesh/collision/camera children in _Ready() so there's no hand-authored
    /// scene file to get wrong without the editor available to verify it. Swap in
    /// real art/animation later without touching this logic.
    /// </summary>
    public partial class PlayerController : CharacterBody3D
    {
        public PlayerStats Stats { get; private set; }
        public PlayerAbilities Abilities { get; private set; }

        /// <summary>Unit vector along the ground towards the mouse.</summary>
        public Vector3 AimDirection => _aimDirection;
        public bool IsDead { get; private set; } = false;

        private const float Gravity = 20f;
        private const float DodgeDistance = 4.0f;
        private const float DodgeDurationSeconds = 0.2f;
        private const float FireCooldownSeconds = 0.35f;
        private const float ProjectileDamage = 10f;
        // However much the cooldown is reduced, rolls can't chain into endless invulnerability.
        private const float MinDodgeCooldownSeconds = DodgeDurationSeconds + 0.15f;
        private const float ReviveInvulnerableSeconds = 2f, ReviveRadius = 4.5f, RevivePush = 16f;

        private const float DeathAnimationSeconds = 1.2f;

        private SurvivorRig _rig;

        private float _dodgeTimeRemaining = 0f;
        private float _dodgeCooldownRemaining = 0f;
        private Vector3 _dodgeDirection = Vector3.Zero;
        private float _fireCooldownRemaining = 0f;
        private bool _invulnerable = false;
        private int _dodgesUsed = 0;
        private float _dodgeRefillRemaining = 0f; // a lone roll of Double Roll comes back by itself
        private float _reviveRemaining = 0f;
        private Vector3 _aimDirection = Vector3.Forward;

        public override void _Ready()
        {
            SetCollisionLayerValue(1, false); // on by default, but layer 1 is the world: it blocks shots and sight
            SetCollisionLayerValue(2, true); // player lives on layer 2
            SetCollisionMaskValue(1, true);  // collide with world/ground
            SetCollisionMaskValue(3, true);  // collide with enemies

            Stats = new PlayerStats();
            AddChild(Stats);
            Stats.Died += OnDied;
            Stats.Revived += OnRevived;

            Abilities = new PlayerAbilities();
            AddChild(Abilities);

            var collisionShape = new CollisionShape3D
            {
                Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.6f },
                Position = new Vector3(0, 0.8f, 0)
            };
            AddChild(collisionShape);

            _rig = new SurvivorRig();
            AddChild(_rig);
            UpgradeManager.Instance.UpgradeApplied += OnUpgradeApplied;

            // Fixed-offset top-down-ish chase camera. This node never rotates
            // (see _PhysicsProcess), so the camera keeps a constant world
            // orientation as its parent translates -- simplest way to get a
            // stable top-down feel without a dedicated camera rig.
            var camera = new Camera3D
            {
                Position = new Vector3(0, 11f, 7f),
                Fov = 55f
            };
            AddChild(camera);
            camera.LookAt(GlobalPosition, Vector3.Up);
            camera.MakeCurrent();
        }

        public override void _ExitTree()
        {
            UpgradeManager.Instance.UpgradeApplied -= OnUpgradeApplied;
        }

        public override void _Input(InputEvent @event)
        {
            if (IsDead) return;

            if (@event is not InputEventKey { Pressed: true, Echo: false } keyEvent) return;

            if (keyEvent.Keycode == Key.Space)
            {
                Vector2 moveInput = GetMoveInput();
                Vector3 direction = moveInput.LengthSquared() > 0.0001f
                    ? new Vector3(moveInput.X, 0, moveInput.Y).Normalized()
                    : _aimDirection;
                TryStartDodge(direction);
            }
            else
            {
                Abilities.TryUse(keyEvent.Keycode);
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (IsDead)
            {
                Velocity = Vector3.Zero;
                return;
            }

            float dt = (float)delta;
            TickTimers(dt);
            HandleAiming();

            if (_dodgeTimeRemaining > 0f)
            {
                Vector3 horizontal = _dodgeDirection * (DodgeDistance / DodgeDurationSeconds);
                Velocity = new Vector3(horizontal.X, Velocity.Y, horizontal.Z);
            }
            else
            {
                Vector2 inputDir = GetMoveInput();
                Vector3 moveDir = new Vector3(inputDir.X, 0, inputDir.Y);
                Velocity = new Vector3(moveDir.X * Stats.MoveSpeed, Velocity.Y, moveDir.Z * Stats.MoveSpeed);
            }

            if (!IsOnFloor())
            {
                Velocity -= new Vector3(0, Gravity * dt, 0);
            }

            MoveAndSlide();
            _rig.Velocity = Velocity;

            if (Input.IsMouseButtonPressed(MouseButton.Left) && _fireCooldownRemaining <= 0f)
            {
                Fire();
            }
        }

        public void ApplyContactDamage(float amount)
        {
            if (_invulnerable || _reviveRemaining > 0f || IsDead) return;
            _rig.PlayHit();
            Sfx.Play(SoundId.PlayerHurt, GlobalPosition);
            Stats.TakeDamage(amount);
        }

        private void TickTimers(float dt)
        {
            if (_dodgeCooldownRemaining > 0f) _dodgeCooldownRemaining -= dt;
            if (_fireCooldownRemaining > 0f) _fireCooldownRemaining -= dt;
            if (_reviveRemaining > 0f) _reviveRemaining -= dt;
            if (_dodgeRefillRemaining > 0f)
            {
                _dodgeRefillRemaining -= dt;
                if (_dodgeRefillRemaining <= 0f) _dodgesUsed = 0;
            }

            if (_dodgeTimeRemaining > 0f)
            {
                _dodgeTimeRemaining -= dt;
                if (_dodgeTimeRemaining <= 0f)
                {
                    _dodgeTimeRemaining = 0f;
                    _invulnerable = false;
                }
            }
        }

        private void TryStartDodge(Vector3 direction)
        {
            if (_dodgeCooldownRemaining > 0f || _dodgeTimeRemaining > 0f) return;
            if (direction.LengthSquared() < 0.0001f) return;

            _dodgeDirection = direction.Normalized();
            _dodgeTimeRemaining = DodgeDurationSeconds;
            float cooldown = Mathf.Max(MinDodgeCooldownSeconds, Stats.DodgeCooldownSeconds);
            if (++_dodgesUsed >= Stats.DodgeCharges)
            {
                _dodgeCooldownRemaining = cooldown;
                _dodgesUsed = 0;
                _dodgeRefillRemaining = 0f;
            }
            else
            {
                _dodgeRefillRemaining = cooldown;
            }
            _invulnerable = true;
            _rig.PlayDodge(_dodgeDirection);
            Effects.Dodge(GetParent<Node3D>(), GlobalPosition);
        }

        private void HandleAiming()
        {
            var camera = GetViewport().GetCamera3D();
            if (camera == null) return;

            Vector2 mousePos = GetViewport().GetMousePosition();
            Vector3 rayOrigin = camera.ProjectRayOrigin(mousePos);
            Vector3 rayDir = camera.ProjectRayNormal(mousePos);

            if (Mathf.Abs(rayDir.Y) <= 0.0001f) return;

            float t = (GlobalPosition.Y - rayOrigin.Y) / rayDir.Y;
            if (t <= 0f) return;

            Vector3 hitPoint = rayOrigin + rayDir * t;
            Vector3 aimVector = hitPoint - GlobalPosition;
            aimVector.Y = 0f;
            if (aimVector.LengthSquared() <= 0.0001f) return;

            _aimDirection = aimVector.Normalized();
            _rig.LookAt(_rig.GlobalPosition + _aimDirection, Vector3.Up);
        }

        private void Fire()
        {
            _fireCooldownRemaining = FireCooldownSeconds / Mathf.Max(0.1f, Stats.FireRateMultiplier);

            var projectile = new Projectile
            {
                Direction = _aimDirection,
                Damage = ProjectileDamage * Stats.DamageMultiplier,
                Power = Stats.DamageMultiplier,
                Pierce = Stats.ShotPierce
            };
            GetParent().AddChild(projectile);
            // GlobalPosition only works once the node is in the scene tree.
            projectile.GlobalPosition = GlobalPosition + _aimDirection * 0.6f + new Vector3(0, 0.9f, 0);

            _rig.PlayShoot();
            Effects.MuzzleFlash(GetParent<Node3D>(), _rig.MuzzlePosition);
            Sfx.Play(SoundId.Shot, _rig.MuzzlePosition);
        }

        private Vector2 GetMoveInput()
        {
            float x = 0f, y = 0f;
            if (Input.IsKeyPressed(Key.D)) x += 1f;
            if (Input.IsKeyPressed(Key.A)) x -= 1f;
            if (Input.IsKeyPressed(Key.S)) y += 1f;
            if (Input.IsKeyPressed(Key.W)) y -= 1f;

            Vector2 v = new Vector2(x, y);
            return v.LengthSquared() > 1f ? v.Normalized() : v;
        }

        // Second Wind: back on their feet, untouchable for a moment, with room to breathe.
        private void OnRevived()
        {
            _reviveRemaining = ReviveInvulnerableSeconds;
            var arena = GetParent<Node3D>();
            foreach (var enemy in EnemyBase.Within(this, GlobalPosition, ReviveRadius))
            {
                Vector3 away = enemy.GlobalPosition - GlobalPosition;
                away.Y = 0f;
                away = away.LengthSquared() > 0.001f ? away.Normalized() : Vector3.Forward;
                enemy.Push(away * RevivePush, ignoreWeight: true);
            }
            Effects.Shockwave(arena, GlobalPosition, ReviveRadius);
            Effects.Upgrade(arena, GlobalPosition, "heal");
        }

        private void OnDied()
        {
            IsDead = true;
            RoundManager.Instance.PlayerDown();
            _rig.PlayDeath(removeCorpse: false);
            Sfx.Play(SoundId.PlayerDeath, GlobalPosition);
            // Let the fall play out before the round ends and the arena is torn down.
            GetTree().CreateTimer(DeathAnimationSeconds, processAlways: false).Timeout += () =>
            {
                // The round timer may have ended this run already; never end the next one.
                if (IsInstanceValid(this) && IsInsideTree()) RoundManager.Instance?.PlayerWiped();
            };
        }

        private void OnUpgradeApplied(string upgradeId) =>
            Effects.Upgrade(GetParent<Node3D>(), GlobalPosition, upgradeId);
    }
}
