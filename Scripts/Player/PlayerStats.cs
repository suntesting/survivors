using Godot;

namespace Survivors
{
    /// <summary>
    /// Runtime stats for the player's current character. The 30-second upgrade
    /// picks (GDD section 3) and, later, skill trees (GDD section 7) both mutate
    /// this at runtime. Alpha keeps a flat stat block; per-class base stats and
    /// weapon-specific stats (GDD sections 5-6) come later.
    /// </summary>
    public partial class PlayerStats : Node
    {
        [Export] public float MaxHealth = 100f;
        [Export] public float MoveSpeed = 6f;
        [Export] public float DodgeCooldownSeconds = 1.0f;
        [Export] public float DamageMultiplier = 1.0f;
        [Export] public float FireRateMultiplier = 1.0f;
        public float PickupRange = 2.2f;

        public float CurrentHealth { get; private set; }

        /// <summary>Upgrades to the deployable skills taken this round.</summary>
        public SkillUpgrades Skills { get; } = new();

        [Signal] public delegate void HealthChangedEventHandler(float current, float max);
        [Signal] public delegate void DiedEventHandler();

        public override void _Ready()
        {
            CurrentHealth = MaxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (CurrentHealth <= 0f) return;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
            if (CurrentHealth <= 0f)
            {
                EmitSignal(SignalName.Died);
            }
        }

        public void Heal(float amount)
        {
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        }

        public void IncreaseMaxHealth(float amount)
        {
            MaxHealth += amount;
            CurrentHealth += amount;
            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        }
    }
}
