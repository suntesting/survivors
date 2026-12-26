using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Each time the player's XP bar fills, freezes the game and
    /// offers one of three upgrades that last for the round. Choices come from the
    /// stat upgrades below, which never run out, and from SkillUpgrades, which do.
    /// In co-op, everyone freezes while the player who levelled up chooses.
    /// </summary>
    public partial class UpgradeManager : Node
    {
        public static UpgradeManager Instance { get; private set; }

        [Signal] public delegate void UpgradeAppliedEventHandler(string upgradeId);

        private int _pendingOffers = 0;
        private PlayerStats _playerStats;
        private UpgradeChoiceUI _ui;
        private readonly Random _rng = new();
        private List<UpgradeDefinition> _statUpgrades;

        public override void _EnterTree()
        {
            Instance = this;
        }

        public override void _Ready()
        {
            XPManager.Instance.LeveledUp += Offer;
            _statUpgrades = BuildStatUpgrades();
        }

        public void BeginForPlayer(PlayerStats playerStats, UpgradeChoiceUI ui)
        {
            _playerStats = playerStats;
            _ui = ui;
            _pendingOffers = 0;
        }

        public void StopForRoundEnd()
        {
            _pendingOffers = 0;
            _playerStats = null;
        }

        /// <summary>Freezes the game for this many choices, one after another.</summary>
        public void Offer(int choices)
        {
            if (_playerStats == null || _playerStats.CurrentHealth <= 0f) return;
            bool alreadyChoosing = _pendingOffers > 0;
            _pendingOffers += choices;
            if (!alreadyChoosing) PresentNextOffer();
        }

        private void PresentNextOffer()
        {
            if (_pendingOffers <= 0)
            {
                GetTree().Paused = false;
                return;
            }

            GetTree().Paused = true;
            var choices = RollThreeChoices();
            _ui.ShowChoices(choices, OnChoiceMade);
        }

        private void OnChoiceMade(UpgradeDefinition chosen)
        {
            Take(chosen);
            _pendingOffers--;
            PresentNextOffer();
        }

        private void Take(UpgradeDefinition upgrade)
        {
            upgrade.Apply(_playerStats);
            RoundManager.Instance.Record.AddUpgrade(upgrade.DisplayName);
            EmitSignal(SignalName.UpgradeApplied, upgrade.Id);
        }

        /// <summary>Takes an upgrade without the popup, for the automated gameplay test. False if it isn't on offer.</summary>
        public bool TakeById(string id)
        {
            var upgrade = _statUpgrades.Concat(SkillChoices()).FirstOrDefault(u => u.Id == id);
            if (upgrade == null) return false;
            Take(upgrade);
            return true;
        }

        /// <summary>Three different upgrades in random order, with at least one for the skills while any are left.</summary>
        private List<UpgradeDefinition> RollThreeChoices()
        {
            var skills = SkillChoices().OrderBy(_ => _rng.Next()).ToList();
            var others = skills.Skip(1).Concat(_statUpgrades).OrderBy(_ => _rng.Next());
            return skills.Take(1).Concat(others).Take(3).OrderBy(_ => _rng.Next()).ToList();
        }

        private IEnumerable<UpgradeDefinition> SkillChoices()
        {
            var taken = _playerStats.Skills;
            return taken.Available.Select(u => new UpgradeDefinition(
                u.Id, u.Name, $"{u.Description} (rank {taken.Rank(u.Id) + 1} of {u.MaxRank})", s => s.Skills.Take(u.Id)));
        }

        private List<UpgradeDefinition> BuildStatUpgrades()
        {
            return new List<UpgradeDefinition>
            {
                new("move_speed", "Fleet Footed", "+8% move speed", s => s.MoveSpeed *= 1.08f),
                new("max_health", "Thick Skin", "+20 max health", s => s.IncreaseMaxHealth(20f)),
                new("damage", "Sharpened Rounds", "+15% weapon damage", s => s.DamageMultiplier *= 1.15f),
                new("fire_rate", "Quick Trigger", "+12% fire rate", s => s.FireRateMultiplier *= 1.12f),
                new("dodge_cooldown", "Light on Your Feet", "-10% dodge cooldown", s => s.DodgeCooldownSeconds *= 0.9f),
                new("heal", "Field Ration", "Heal 30 health now", s => s.Heal(30f)),
            };
        }
    }
}
