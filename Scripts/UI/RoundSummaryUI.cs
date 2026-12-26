using Godot;
using System;

namespace Survivors
{
    /// <summary>Shown when a round ends (GDD section 9): how it went and what it earned. Continue leads to the skill tree.</summary>
    public partial class RoundSummaryUI : CanvasLayer
    {
        // Long enough that a click meant for a zombie doesn't skip the screen.
        private const float ContinueDelaySeconds = 0.7f;

        private static readonly Color Won = new("7fe08a"), Lost = new("ff7a5c"), Quiet = new("a3a9b2");

        private Label _title;
        private GridContainer _rows;
        private Label _upgrades;
        private Button _continue;
        private Action _onContinue;

        public override void _Ready()
        {
            var panel = new PanelContainer
            {
                AnchorLeft = 0.25f,
                AnchorRight = 0.75f,
                AnchorTop = 0.1f,
                AnchorBottom = 0.1f, // as tall as its contents
                GrowVertical = Control.GrowDirection.End
            };
            AddChild(panel);

            var margin = new MarginContainer();
            foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 24);
            panel.AddChild(margin);

            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", 12);
            margin.AddChild(column);

            _title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            _title.AddThemeFontSizeOverride("font_size", 34);
            column.AddChild(_title);
            column.AddChild(new HSeparator());

            _rows = new GridContainer { Columns = 2 };
            _rows.AddThemeConstantOverride("h_separation", 24);
            column.AddChild(_rows);
            column.AddChild(new HSeparator());

            column.AddChild(new Label { Text = "Upgrades taken", Modulate = Quiet });
            _upgrades = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
            column.AddChild(_upgrades);

            _continue = new Button { Text = "Continue" };
            _continue.Pressed += OnContinuePressed;
            column.AddChild(_continue);

            Visible = false;
        }

        /// <summary>Shows the round that just ended. Call it after the win has been banked.</summary>
        public void Open(bool won, RoundManager round, XPManager winnings, int pointsToSpend, Action onContinue)
        {
            _onContinue = onContinue;
            _title.Text = won ? "YOU SURVIVED!" : "YOU'RE ELIMINATED!";
            _title.Modulate = won ? Won : Lost;

            foreach (Node child in _rows.GetChildren()) child.Free();
            float survived = Mathf.Min(round.ElapsedSeconds, round.RoundLengthSeconds);
            AddRow("Time survived", $"{RoundRecord.FormatTime(survived)} of {RoundRecord.FormatTime(round.RoundLengthSeconds)}");
            AddRow("Enemies destroyed", round.Record.TotalKills.ToString());
            foreach (var kind in Enum.GetValues<EnemyKind>())
            {
                AddRow($"    {EnemyData.Of(GameModeConfig.Instance.CurrentStage, kind).Name}", round.Record.Kills(kind).ToString(), Quiet);
            }
            AddRow("Prize money", $"${winnings.Cash:N0}");
            AddRow("Level reached", winnings.Progress.Level.ToString());
            AddRow("Skill points earned", won ? $"+{SkillTreeData.PointsPerWin} ({pointsToSpend} to spend)" : "None: survive the full round");
            _upgrades.Text = round.Record.UpgradeList;

            _continue.Disabled = true;
            GetTree().CreateTimer(ContinueDelaySeconds).Timeout += () => _continue.Disabled = false;
            Visible = true;
        }

        private void AddRow(string name, string value, Color? color = null)
        {
            _rows.AddChild(new Label
            {
                Text = name,
                Modulate = color ?? Colors.White,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            });
            _rows.AddChild(new Label
            {
                Text = value,
                Modulate = color ?? Colors.White,
                HorizontalAlignment = HorizontalAlignment.Right
            });
        }

        private void OnContinuePressed()
        {
            Sfx.Play(SoundId.Click);
            Visible = false;
            _onContinue?.Invoke();
        }
    }
}
