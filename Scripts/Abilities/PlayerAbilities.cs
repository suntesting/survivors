using Godot;

namespace Survivors
{
    /// <summary>The player's three skill slots: cooldowns, and putting each skill into the arena.</summary>
    public partial class PlayerAbilities : Node
    {
        private const float PlaceDistance = 1.7f;
        private const uint WorldLayer = 1;

        private readonly float[] _cooldowns = new float[AbilityData.All.Count];
        private PlayerController _player;

        public override void _Ready() => _player = GetParent<PlayerController>();

        /// <summary>Seconds until the slot can be used again; 0 when ready.</summary>
        public float CooldownRemaining(int slot) => _cooldowns[slot];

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
                if ((Key)ability.Key != key) continue;
                if (_cooldowns[slot] > 0f) return false;
                _cooldowns[slot] = ability.CooldownSeconds;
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
                    arena.AddChild(new Turret { Power = power, Position = PlacementPoint() });
                    break;
                case AbilityData.SpikeTrap:
                    arena.AddChild(new SpikeTrap { Power = power, Position = PlacementPoint() });
                    break;
                case AbilityData.Shockwave:
                    Shockwave(arena, power);
                    break;
            }
        }

        private void Shockwave(Node3D arena, float power)
        {
            Vector3 center = _player.GlobalPosition;
            Effects.Shockwave(arena, center, AbilityData.ShockwaveRadius);
            foreach (var enemy in EnemyBase.Within(_player, center, AbilityData.ShockwaveRadius))
            {
                Vector3 away = enemy.GlobalPosition - center;
                away.Y = 0f;
                away = away.LengthSquared() > 0.001f ? away.Normalized() : Vector3.Forward;
                enemy.Push(away * AbilityData.ShockwavePush);
                enemy.TakeDamage(AbilityData.ShockwaveDamage * power);
            }
        }

        /// <summary>On the ground just ahead of where the player aims, or closer if something is in the way.</summary>
        private Vector3 PlacementPoint()
        {
            Vector3 feet = _player.GlobalPosition, knee = feet + Vector3.Up * 0.4f;
            Vector3 reach = _player.AimDirection * PlaceDistance;
            var ray = PhysicsRayQueryParameters3D.Create(knee, knee + _player.AimDirection * (PlaceDistance + 0.5f), WorldLayer);
            var hit = _player.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if (hit.Count > 0)
            {
                float room = knee.DistanceTo((Vector3)hit["position"]) - 0.5f;
                reach = _player.AimDirection * Mathf.Max(0f, room);
            }
            return new Vector3(feet.X + reach.X, 0f, feet.Z + reach.Z);
        }
    }
}
