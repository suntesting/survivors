using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Fires the 30-second upgrade-choice interruption from
    /// GDD section 3/3.1: a fixed real-time timer in every mode, with Fast/Blitz
    /// granting 2 upgrade picks on some/all interruptions instead of firing more
    /// often, so every mode nets exactly 40 upgrades per player.
    ///
    /// Alpha scope: single local player, so "every player independently offered
    /// a choice" collapses to one UI flow. Choices come from the stat upgrades
    /// below, which never run out, and from SkillUpgrades, which do.
    ///
    /// Register as an autoload named "UpgradeManager" in project.godot.
    /// </summary>
    public partial class UpgradeManager : Node
    {
        public static UpgradeManager Instance { get; private set; }

        [Signal] public delegate void UpgradeAppliedEventHandler(string upgradeId);

        private Timer _timer;
        private int _interruptionIndex = 0;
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
            _timer = new Timer
            {
                WaitTime = GameModeConfig.UpgradeIntervalSeconds,
                OneShot = false,
                Autostart = false
            };
            AddChild(_timer);
            _timer.Timeout += OnTimerTimeout;

            _statUpgrades = BuildStatUpgrades();
        }

        public void BeginForPlayer(PlayerStats playerStats, UpgradeChoiceUI ui)
        {
            _playerStats = playerStats;
            _ui = ui;
            _interruptionIndex = 0;
            _timer.Start();
        }

        public void StopForRoundEnd()
        {
            _timer.Stop();
        }

        private void OnTimerTimeout()
        {
            _interruptionIndex++;
            _pendingOffers = GameModeConfig.Instance.UpgradesForInterruption(_interruptionIndex);
            PresentNextOffer();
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
