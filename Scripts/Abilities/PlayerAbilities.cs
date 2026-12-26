using Godot;

namespace Survivors
{
    /// <summary>The player's skill slots: cooldowns, and putting each skill into the arena.</summary>
    public partial class PlayerAbilities : Node
    {
        private const float PlaceDistance = 1.7f, TurretSpacing = 1.2f;
        private const uint WorldLayer = 1;

        private readonly float[] _cooldowns = new float[AbilityData.All.Count];
        private PlayerController _player;

        public override void _Ready() => _player = GetParent<PlayerController>();

        /// <summary>Seconds until the slot can be used again; 0 when ready.</summary>
        public float CooldownRemaining(int slot) => _cooldowns[slot];

        /// <summary>How much of the slot's cooldown is left, from 1 just after use to 0 when ready.</summary>
        public float CooldownFraction(int slot) => Mathf.Min(1f, _cooldowns[slot] / CooldownSeconds(slot));

        /// <summary>The grenade has to be bought in the skill tree; the rest are always there.</summary>
        public bool IsUnlocked(int slot) => AbilityData.All[slot].Id != AbilityData.Grenade || _player.Stats.HasGrenade;

        private float CooldownSeconds(int slot) =>
            AbilityData.All[slot].CooldownSeconds * Skills.CooldownFactor * _player.Stats.CooldownMultiplier;

        private SkillUpgrades Skills => _player.Stats.Skills;

        public override void _PhysicsProcess(double delta)
        {
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                _cooldowns[i] = Mathf.Max(0f, _cooldowns[i] - (float)delta);
            }
        }

        /// <summary>Uses the skill bound to this key. Returns false if there is none, or it's still cooling down.</summary>
        public bool TryUse(Key key)
        {
            for (int slot = 0; slot < AbilityData.All.Count; slot++)
            {
                var ability = AbilityData.All[slot];
                if ((Key)ability.Key != key || !IsUnlocked(slot)) continue;
                if (_cooldowns[slot] > 0f) return false;
                _cooldowns[slot] = CooldownSeconds(slot);
                Use(ability.Id);
                return true;
            }
            return false;
        }

        private void Use(string id)
        {
            var arena = _player.GetParent<Node3D>();
            float power = _player.Stats.DamageMultiplier;
            switch (id)
            {
                case AbilityData.Turret:
                    for (int i = 0; i < Skills.TurretCount; i++)
                    {
                        float side = (i - (Skills.TurretCount - 1) / 2f) * TurretSpacing;
                        arena.AddChild(new Turret
                        {
                            Power = power, Seconds = Skills.TurretSeconds, ShotInterval = Skills.TurretShotInterval,
                            Position = PlacementPoint(side)
                        });
                    }
                    break;
                case AbilityData.SpikeTrap:
                    arena.AddChild(new SpikeTrap
                    {
                        Power = power, Radius = Skills.TrapRadius, Damage = Skills.TrapDamage, Position = PlacementPoint()
                    });
                    break;
                case AbilityData.Shockwave:
                    Shockwave(arena, power);
                    break;
                case AbilityData.Grenade:
                    ThrowGrenade(arena, power);
                    break;
            }
        }

        private void ThrowGrenade(Node3D arena, float power)
        {
            Vector3 from = _player.GlobalPosition + Vector3.Up * 1.2f;
            // Lobbed over low cover, but walls and containers stop it short.
            Vector3 point = Reach(_player.GlobalPosition, _player.AimDirection, AbilityData.GrenadeRange, height: 1.8f);

            // It comes to rest on top of whatever is there.
            var down = PhysicsRayQueryParameters3D.Create(new Vector3(point.X, 3f, point.Z), new Vector3(point.X, -0.5f, point.Z), WorldLayer);
            var ground = _player.GetWorld3D().DirectSpaceState.IntersectRay(down);
            point.Y = ground.Count > 0 ? Mathf.Max(0f, ((Vector3)ground["position"]).Y) : 0f;

            arena.AddChild(new Grenade { Power = power, From = from, To = point });
            Sfx.Play(SoundId.Dodge, from);
        }

        private void Shockwave(Node3D arena, float power)
        {
            Vector3 center = _player.GlobalPosition;
            Effects.Shockwave(arena, center, Skills.ShockwaveRadius);
            foreach (var enemy in EnemyBase.Within(_player, center, Skills.ShockwaveRadius))
            {
                Vector3 away = enemy.GlobalPosition - center;
                away.Y = 0f;
                away = away.LengthSquared() > 0.001f ? away.Normalized() : Vector3.Forward;
                enemy.Push(away * Skills.ShockwavePush, Skills.ShockwaveMovesBrutes);
                enemy.TakeDamage(AbilityData.ShockwaveDamage * power);
            }
        }

        /// <summary>On the ground just ahead of where the player aims, this far to the side, or closer if something is in the way.</summary>
        private Vector3 PlacementPoint(float side = 0f)
        {
            Vector3 ahead = _player.AimDirection, right = new(-ahead.Z, 0, ahead.X);
            Vector3 point = Reach(_player.GlobalPosition, ahead, PlaceDistance);
            point = Reach(point, right * Mathf.Sign(side), Mathf.Abs(side));
            return new Vector3(point.X, 0f, point.Z);
        }

        /// <summary>As far as this from a point, stopping short of anything solid.</summary>
        private Vector3 Reach(Vector3 from, Vector3 direction, float distance, float height = 0.4f)
        {
            if (distance <= 0f) return from;
            Vector3 knee = from + Vector3.Up * height;
            var ray = PhysicsRayQueryParameters3D.Create(knee, knee + direction * (distance + 0.5f), WorldLayer);
            var hit = _player.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if (hit.Count > 0) distance = Mathf.Max(0f, knee.DistanceTo((Vector3)hit["position"]) - 0.5f);
            return from + direction * distance;
        }
    }
}
