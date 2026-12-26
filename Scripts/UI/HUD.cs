using Godot;

namespace Survivors
{
    /// <summary>Always-on HUD: round timer, player HP, shared XP total.</summary>
    public partial class HUD : CanvasLayer
    {
        private Label _timerLabel;
        private Label _healthLabel;
        private Label _xpLabel;
        private AbilityBar _abilityBar;

        public override void _Ready()
        {
            var margin = new MarginContainer
            {
                AnchorLeft = 0f,
                AnchorRight = 0f,
                AnchorTop = 0f,
                AnchorBottom = 0f,
                OffsetLeft = 16,
                OffsetTop = 16,
                OffsetRight = 320,
                OffsetBottom = 110
            };
            AddChild(margin);

            var vbox = new VBoxContainer();
            margin.AddChild(vbox);

            _timerLabel = new Label { Text = "20:00" };
            _healthLabel = new Label { Text = "HP: 100 / 100" };
            _xpLabel = new Label { Text = "XP: 0" };
            vbox.AddChild(_timerLabel);
            vbox.AddChild(_healthLabel);
            vbox.AddChild(_xpLabel);

            _abilityBar = new AbilityBar();
            AddChild(_abilityBar);

            RoundManager.Instance.TimeRemainingChanged += OnTimeRemainingChanged;
            XPManager.Instance.XPChanged += OnXPChanged;
        }

        private void OnTimeRemainingChanged(float secondsRemaining)
        {
            int minutes = (int)(secondsRemaining / 60f);
            int seconds = (int)(secondsRemaining % 60f);
            _timerLabel.Text = $"{minutes:00}:{seconds:00}";
        }

        private void OnXPChanged()
        {
            _xpLabel.Text = $"Level {XPManager.Instance.Level}: {XPManager.Instance.CurrentXP} / {XPManager.Instance.Progress.XPForNextLevel}";
        }

        public void ShowAbilities(PlayerAbilities abilities) => _abilityBar.Show(abilities);

        public void SetHealth(float current, float max)
        {
            _healthLabel.Text = $"HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }
}
