using Godot;
using System.Globalization;

namespace Survivors
{
    /// <summary>
    /// Always-on TV overlay: the XP bar across the top, the round clock under it,
    /// health on the left, prize money on the right, skills at the bottom, and the
    /// announcer.
    /// </summary>
    public partial class HUD : CanvasLayer
    {
        private const float BarHeight = 24f;

        private Label _timerLabel;
        private Label _healthLabel;
        private Label _levelLabel;
        private Label _xpLabel;
        private Label _cashLabel;
        private ProgressBar _healthBar;
        private ProgressBar _xpBar;
        private AbilityBar _abilityBar;
        private Announcer _announcer;
        private float _shownCash;
        private float _cashPop;
        private int _writtenCash;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // the money keeps counting while a prize is picked
            var root = new Control { Theme = MenuTheme.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
            root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddChild(root);

            // XP, edge to edge.
            _xpBar = Bar(root, MenuTheme.Cyan.Darkened(0.45f), MenuTheme.Cyan);
            Place(_xpBar, 0f, 0f, 1f, 0f, 0, 0, 0, BarHeight);
            _levelLabel = Text(_xpBar, "LEVEL 1", 17, MenuTheme.Gold);
            Place(_levelLabel, 0f, 0f, 0f, 1f, 12, -1, 140, 0);
            _xpLabel = Text(_xpBar, "0 / 20 XP", 15, MenuTheme.Text);
            _xpLabel.HorizontalAlignment = HorizontalAlignment.Right;
            Place(_xpLabel, 1f, 0f, 1f, 1f, -200, -1, -12, 0);

            var clock = Box(root, MenuTheme.Pink);
            Place(clock, 0.5f, 0f, 0.5f, 0f, -92, BarHeight + 8, 92, BarHeight + 76);
            _timerLabel = Text(clock, "20:00", 46, MenuTheme.Text);
            _timerLabel.HorizontalAlignment = HorizontalAlignment.Center;

            var health = Box(root, MenuTheme.Cyan);
            Place(health, 0f, 0f, 0f, 0f, 12, BarHeight + 8, 272, BarHeight + 52);
            _healthBar = Bar(health, MenuTheme.Good.Darkened(0.45f), MenuTheme.Good);
            _healthBar.Value = 1;
            _healthLabel = Text(_healthBar, "HP: 100 / 100", 18, MenuTheme.Text);
            _healthLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _healthLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

            var prize = Box(root, MenuTheme.Gold);
            Place(prize, 1f, 0f, 1f, 0f, -232, BarHeight + 8, -12, BarHeight + 76);
            var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            column.AddThemeConstantOverride("separation", -4);
            prize.AddChild(column);
            var caption = Text(column, "PRIZE MONEY", 13, MenuTheme.Pink);
            caption.HorizontalAlignment = HorizontalAlignment.Right;
            _cashLabel = Text(column, "$0", 34, MenuTheme.Gold);
            _cashLabel.HorizontalAlignment = HorizontalAlignment.Right;

            _abilityBar = new AbilityBar();
            root.AddChild(_abilityBar);

            _announcer = new Announcer();
            root.AddChild(_announcer);

            RoundManager.Instance.TimeRemainingChanged += OnTimeRemainingChanged;
            XPManager.Instance.XPChanged += OnXPChanged;
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            float dt = (float)delta;

            // The money rolls up to its new total.
            float cash = XPManager.Instance.Cash;
            _shownCash = Mathf.MoveToward(_shownCash, cash, Mathf.Max(600f, Mathf.Abs(cash - _shownCash) * 5f) * dt);
            int whole = (int)_shownCash;
            if (whole != _writtenCash)
            {
                if (whole > _writtenCash) _cashPop = 1f;
                _writtenCash = whole;
                _cashLabel.Text = "$" + whole.ToString("N0", CultureInfo.InvariantCulture);
            }
            _cashPop = Mathf.MoveToward(_cashPop, 0f, dt * 5f);
            _cashLabel.PivotOffset = new Vector2(_cashLabel.Size.X, _cashLabel.Size.Y / 2f);
            _cashLabel.Scale = Vector2.One * (1f + 0.12f * _cashPop);
        }

        private void OnTimeRemainingChanged(float secondsRemaining)
        {
            int minutes = (int)(secondsRemaining / 60f);
            int seconds = (int)(secondsRemaining % 60f);
            _timerLabel.Text = $"{minutes:00}:{seconds:00}";
            // Red for the last minute, flashing for the last ten seconds.
            Color color = secondsRemaining > 60f ? MenuTheme.Text
                : secondsRemaining > 10f || secondsRemaining % 1f > 0.5f ? MenuTheme.Bad : MenuTheme.Gold;
            _timerLabel.AddThemeColorOverride("font_color", color);
        }

        private void OnXPChanged()
        {
            var xp = XPManager.Instance;
            _xpBar.Value = xp.Progress.Fraction;
            _levelLabel.Text = $"LEVEL {xp.Level}";
            _xpLabel.Text = $"{xp.CurrentXP} / {xp.Progress.XPForNextLevel} XP";
            if (xp.Cash < _shownCash) _shownCash = xp.Cash; // a new round starts from nothing
        }

        public void ShowAbilities(PlayerAbilities abilities) => _abilityBar.Show(abilities);

        public void SetHealth(float current, float max)
        {
            _healthLabel.Text = $"HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            _healthBar.Value = max > 0f ? current / max : 0f;
            Color fill = _healthBar.Value < 0.3 ? MenuTheme.Bad : MenuTheme.Good;
            _healthBar.AddThemeStyleboxOverride("fill", MenuTheme.Box(fill.Darkened(0.45f), fill, 2, 4, 0));
            _announcer.OnHealth(current, max);
        }

        private static void Place(Control control, float left, float top, float right, float bottom,
            float offsetLeft, float offsetTop, float offsetRight, float offsetBottom)
        {
            control.AnchorLeft = left;
            control.AnchorTop = top;
            control.AnchorRight = right;
            control.AnchorBottom = bottom;
            control.OffsetLeft = offsetLeft;
            control.OffsetTop = offsetTop;
            control.OffsetRight = offsetRight;
            control.OffsetBottom = offsetBottom;
        }

        private static PanelContainer Box(Control parent, Color border)
        {
            var box = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            box.AddThemeStyleboxOverride("panel", MenuTheme.Box(new Color(MenuTheme.Night, 0.85f), border, 3, 10, 6));
            parent.AddChild(box);
            return box;
        }

        private static ProgressBar Bar(Control parent, Color fill, Color edge)
        {
            var bar = new ProgressBar
            {
                MaxValue = 1, Step = 0, ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsVertical = Control.SizeFlags.Fill // progress bars shrink to a sliver by default
            };
            bar.AddThemeStyleboxOverride("background", MenuTheme.Box(new Color(MenuTheme.Night, 0.88f), MenuTheme.PanelLight, 2, 4, 0));
            bar.AddThemeStyleboxOverride("fill", MenuTheme.Box(fill, edge, 2, 4, 0));
            parent.AddChild(bar);
            return bar;
        }

        private static Label Text(Control parent, string text, int size, Color color)
        {
            var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", MenuTheme.Night);
            label.AddThemeConstantOverride("outline_size", 5);
            parent.AddChild(label);
            return label;
        }
    }
}
