using Godot;
using System;
using System.Globalization;

namespace Survivors
{
    /// <summary>Shown when a round ends (GDD section 9): how it went and what it earned. Continue, or Esc, leads to the skill tree.</summary>
    public partial class RoundSummaryUI : MenuScreen
    {
        // Long enough that a click meant for an enemy doesn't skip the screen.
        private const float ContinueDelaySeconds = 0.7f;

        private Label _title;
        private GridContainer _rows;
        private Label _upgrades;
        private Button _continue;
        private Action _onContinue;

        protected override void Build()
        {
            var column = CentredColumn(640);
            column.AddThemeConstantOverride("separation", 10);
            _title = MakeHeading("", 48);
            column.AddChild(_title);

            var panel = new PanelContainer();
            column.AddChild(panel);
            var inside = new VBoxContainer();
            inside.AddThemeConstantOverride("separation", 8);
            panel.AddChild(inside);

            _rows = new GridContainer { Columns = 2 };
            _rows.AddThemeConstantOverride("h_separation", 24);
            inside.AddChild(_rows);
            inside.AddChild(new HSeparator());

            inside.AddChild(MakeLabel("Prizes taken", 15, MenuTheme.Quiet));
            // Up to 14 different prizes can be taken, so long lists scroll.
            var scroll = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(0, 76),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            _upgrades = MakeLabel("", 15);
            _upgrades.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _upgrades.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            scroll.AddChild(_upgrades);
            inside.AddChild(scroll);

            _continue = MakeButton("Continue", Continue, 24);
            column.AddChild(_continue);
        }

        protected override bool OnEscape()
        {
            if (!_continue.Disabled) Continue();
            return true;
        }
        /// <summary>Shows the round that just ended. Call it after the win has been banked.</summary>
        public void Open(bool won, RoundManager round, XPManager winnings, int pointsToSpend, Action onContinue)
        {
            _onContinue = onContinue;
            _title.Text = won ? "YOU SURVIVED!" : "YOU'RE ELIMINATED!";
            _title.AddThemeColorOverride("font_color", won ? MenuTheme.Good : MenuTheme.Bad);

            foreach (Node child in _rows.GetChildren()) child.Free();
            float survived = Mathf.Min(round.ElapsedSeconds, round.RoundLengthSeconds);
            AddRow("Time survived", $"{RoundRecord.FormatTime(survived)} of {RoundRecord.FormatTime(round.RoundLengthSeconds)}");
            AddRow("Enemies destroyed", round.Record.TotalKills.ToString());
            foreach (var kind in Enum.GetValues<EnemyKind>())
            {
                AddRow($"    {EnemyData.Of(GameModeConfig.Instance.CurrentStage, kind).Name}", round.Record.Kills(kind).ToString(), MenuTheme.Quiet);
            }
            AddRow("Prize money", "$" + winnings.Cash.ToString("N0", CultureInfo.InvariantCulture));
            AddRow("Level reached", winnings.Progress.Level.ToString());
            AddRow("Skill points earned", won ? $"+{SkillTreeData.PointsPerWin} ({pointsToSpend} to spend)" : "None: survive the full round");
            _upgrades.Text = round.Record.UpgradeList;

            _continue.Disabled = true;
            GetTree().CreateTimer(ContinueDelaySeconds).Timeout += () => _continue.Disabled = false;
            Visible = true;
        }

        private void AddRow(string name, string value, Color? color = null)
        {
            var label = MakeLabel(name, color == null ? 18 : 15, color);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _rows.AddChild(label);
            var amount = MakeLabel(value, color == null ? 18 : 15, color ?? MenuTheme.Gold);
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            _rows.AddChild(amount);
        }

        private void Continue()
        {
            Visible = false;
            _onContinue?.Invoke();
        }
    }
}