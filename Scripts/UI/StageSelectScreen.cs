using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>Pick a stage and a round length, then start the show. Sets GameModeConfig.</summary>
    public partial class StageSelectScreen : MenuScreen
    {
        private const float CardWidth = 350f;

        private sealed record Card(StageInfo Stage, PanelContainer Panel, Button Button, Label Status, ProgressBar Progress);

        private Action _onStart, _onBack;
        private Button _play;
        private Label _modeHint;
        private readonly List<Card> _cards = new();
        private readonly List<(RoundMode Mode, Button Button)> _modes = new();

        protected override void Build()
        {
            var column = CentredColumn(0, 9);
            column.AddChild(MakeHeading("CHOOSE YOUR STAGE"));

            var grid = new GridContainer { Columns = 3 };
            grid.AddThemeConstantOverride("h_separation", 14);
            grid.AddThemeConstantOverride("v_separation", 14);
            column.AddChild(grid);
            foreach (var stage in StageData.All) grid.AddChild(MakeCard(stage));

            var modes = MakeRow();
            column.AddChild(modes);
            modes.AddChild(MakeLabel("Round length", 18, MenuTheme.Cyan));
            foreach (var mode in Enum.GetValues<RoundMode>())
            {
                int minutes = (int)(RoundModeMath.RoundLengthSeconds(mode) / 60f);
                var button = MakeButton($"{mode} {minutes}:00", () =>
                {
                    GameModeConfig.Instance.CurrentMode = mode;
                    Refresh();
                }, 18);
                button.ToggleMode = true;
                button.CustomMinimumSize = new Vector2(190, 0);
                modes.AddChild(button);
                _modes.Add((mode, button));
            }
            _modeHint = MakeLabel("", 15, MenuTheme.Quiet, true);
            column.AddChild(_modeHint);

            var buttons = MakeRow(20);
            column.AddChild(buttons);
            var back = MakeButton("Back", Back, 22);
            back.CustomMinimumSize = new Vector2(270, 50);
            buttons.AddChild(back);
            _play = MakeButton("Start Show", () => { Visible = false; _onStart(); }, 24);
            _play.CustomMinimumSize = new Vector2(270, 50);
            buttons.AddChild(_play);
        }

        public void Open(Action onStart, Action onBack)
        {
            (_onStart, _onBack) = (onStart, onBack);
            var config = GameModeConfig.Instance;
            if (!SaveManager.Instance.IsStageUnlocked(config.CurrentStage)) config.CurrentStage = StageId.Zombies;
            Visible = true;
            Refresh();
        }

        protected override void OnShown() => _play.GrabFocus();

        protected override bool OnEscape()
        {
            Sfx.Play(SoundId.Click);
            Back();
            return true;
        }

        private void Back()
        {
            Visible = false;
            _onBack();
        }

        private PanelContainer MakeCard(StageInfo stage)
        {
            var panel = new PanelContainer { CustomMinimumSize = new Vector2(CardWidth, 0) };
            var content = new VBoxContainer();
            content.AddThemeConstantOverride("separation", 6);
            panel.AddChild(content);

            var button = MakeButton(stage.Name, () =>
            {
                GameModeConfig.Instance.CurrentStage = stage.Id;
                Refresh();
            }, 19);
            content.AddChild(button);

            var tagline = MakeLabel(stage.Tagline, 14, MenuTheme.Text, true);
            tagline.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tagline.VerticalAlignment = VerticalAlignment.Center;
            tagline.CustomMinimumSize = new Vector2(CardWidth - 24, 30);
            content.AddChild(tagline);

            var status = MakeLabel("", 13, MenuTheme.Quiet, true);
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.CustomMinimumSize = new Vector2(CardWidth - 24, 22);
            content.AddChild(status);

            var progress = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
            content.AddChild(progress);

            _cards.Add(new Card(stage, panel, button, status, progress));
            return panel;
        }

        private void Refresh()
        {
            var save = SaveManager.Instance;
            var config = GameModeConfig.Instance;
            bool shortModes = save.HasWon(config.CurrentStage);
            if (!shortModes) config.CurrentMode = RoundMode.Standard;

            foreach (var card in _cards)
            {
                var (stage, panel, button, status, progress) = card;
                bool unlocked = save.IsStageUnlocked(stage.Id);
                bool selected = stage.Id == config.CurrentStage;
                panel.AddThemeStyleboxOverride("panel", MenuTheme.Box(
                    selected ? MenuTheme.PanelLight : MenuTheme.Panel,
                    selected ? MenuTheme.Gold : unlocked ? MenuTheme.Cyan : MenuTheme.Quiet.Darkened(0.55f),
                    selected ? 5 : 2, 12, 12));
                button.Disabled = !unlocked;
                button.Text = $"{stage.Name}{(selected ? "  - SELECTED" : unlocked ? "" : "  - LOCKED")}";
                status.Text = unlocked
                    ? save.HasWon(stage.Id) ? "Survived! Fast and Blitz are open" : "Open for contestants"
                    : $"Invest {stage.PointsToUnlock} points in one contestant: {save.BestInvestment} / {stage.PointsToUnlock}";
                status.AddThemeColorOverride("font_color", unlocked ? MenuTheme.Good : MenuTheme.Quiet);
                progress.MaxValue = Math.Max(1, stage.PointsToUnlock);
                progress.Value = save.BestInvestment;
                progress.Modulate = unlocked ? Colors.Transparent : Colors.White; // keeps the card's height
            }

            foreach (var (mode, button) in _modes)
            {
                button.Disabled = mode != RoundMode.Standard && !shortModes;
                button.SetPressedNoSignal(mode == config.CurrentMode);
            }
            _modeHint.Text = shortModes
                ? "Shorter rounds send out the same number of enemies, faster"
                : $"Survive {StageData.Of(config.CurrentStage).Name} once to unlock Fast and Blitz";
        }
    }
}
