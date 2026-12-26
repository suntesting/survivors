using Godot;

namespace Survivors
{
    /// <summary>
    /// Esc during a round: Resume, Settings or Give Up. Leaves alone a game that
    /// something else has paused (the upgrade popup), and only unpauses its own pause.
    /// </summary>
    public partial class PauseMenu : MenuScreen
    {
        /// <summary>The settings screen to open from here.</summary>
        public SettingsScreen Settings;

        private Button _resume;
        private bool _pausedTree, _inSettings;

        protected override Control MakeBackdrop() => new ColorRect { Color = new Color(MenuTheme.Night, 0.78f) };

        protected override void Build()
        {
            ProcessMode = ProcessModeEnum.Always;

            var column = CentredColumn(0);
            var panel = new PanelContainer { CustomMinimumSize = new Vector2(360, 0) };
            column.AddChild(panel);
            var buttons = new VBoxContainer();
            buttons.AddThemeConstantOverride("separation", 12);
            panel.AddChild(buttons);
            buttons.AddChild(MakeHeading("COMMERCIAL BREAK", 28));
            buttons.AddChild(MakeLabel("The show is paused", 16, MenuTheme.Quiet, true));
            _resume = MakeButton("Resume", Close, 24);
            buttons.AddChild(_resume);
            buttons.AddChild(MakeButton("Settings", OpenSettings));
            buttons.AddChild(MakeButton("Give Up", GiveUp));

            RoundManager.Instance.RoundEnded += OnRoundEnded;
        }

        public void Open()
        {
            if (Visible || _inSettings || !RoundManager.Instance.IsRoundActive || GetTree().Paused) return;
            _pausedTree = true;
            GetTree().Paused = true;
            Visible = true;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (_inSettings || !@event.IsActionPressed("ui_cancel")) return; // settings handles its own Esc
            var viewport = GetViewport();
            if (Visible)
            {
                Sfx.Play(SoundId.Click);
                Close();
            }
            else
            {
                Open();
                if (!Visible) return;
            }
            viewport.SetInputAsHandled();
        }

        protected override void OnShown() => _resume.GrabFocus();

        private void Close()
        {
            Visible = false;
            if (_pausedTree) GetTree().Paused = false;
            _pausedTree = false;
        }

        private void OpenSettings()
        {
            _inSettings = true;
            Visible = false;
            Settings.Open(() =>
            {
                _inSettings = false;
                Visible = true;
            });
        }

        private void GiveUp()
        {
            Close();
            RoundManager.Instance.PlayerWiped();
        }

        private void OnRoundEnded(bool won)
        {
            if (_inSettings) Settings.Visible = false;
            _inSettings = false;
            Close();
        }
    }
}
