using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Survivors
{
    /// <summary>
    /// The selected class's permanent tree: a column per branch, nodes top to bottom
    /// in the order they open. Spend points, or take them all back. Laid out for a
    /// 1152x648 window and scaled up with larger ones.
    /// </summary>
    public partial class SkillTreeScreen : MenuScreen
    {
        private const float BaseWidth = 1152f, BaseHeight = 648f;
        private const float ColumnWidth = 360f, ColumnGap = 18f, CardHeight = 84f, LinkHeight = 10f;

        private sealed record Card(SkillNodeDefinition Node, PanelContainer Panel, Button Button,
            List<Panel> Pips, Label Reason, ColorRect Link);

        private Action _onDone;
        private float _k = 1f; // how much bigger than the base layout
        private Control _content, _confirm, _celebration;
        private Label _spend, _invested, _progressText, _confirmText;
        private ProgressBar _progress;
        private Button _reset;
        private readonly List<Card> _cards = new();

        protected override void Build() => GetViewport().SizeChanged += () => { if (Visible) Rebuild(); };

        public void Open(Action onDone)
        {
            _onDone = onDone;
            Rebuild();
            Visible = true;
        }

        public override void _Input(InputEvent @event)
        {
            if (!Visible || @event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
            GetViewport().SetInputAsHandled();
            Sfx.Play(SoundId.Click);
            if (_confirm.Visible) _confirm.Visible = false;
            else Done();
        }

        private void Done()
        {
            Visible = false;
            // A reset can lock the stage that was picked last.
            if (!SaveManager.Instance.IsStageUnlocked(GameModeConfig.Instance.CurrentStage))
            {
                GameModeConfig.Instance.CurrentStage = StageId.Zombies;
            }
            _onDone();
        }

        private void Buy(string nodeId)
        {
            var save = SaveManager.Instance;
            int before = save.BestInvestment;
            if (!save.TrySpendPoint(nodeId)) return;
            Update();
            var stage = StageData.NewlyUnlocked(before, save.BestInvestment);
            if (stage != null) Celebrate(stage);
        }

        private void AskReset()
        {
            _confirmText.Text = $"Get all {SaveManager.Instance.PointsInvested} invested points back?\nStages they opened may lock again.";
            _confirm.Visible = true;
        }

        private void Reset()
        {
            _confirm.Visible = false;
            _celebration?.Hide();
            SaveManager.Instance.Respec();
            Update();
        }

        // ---- Layout ----

        private int Px(float size) => Mathf.RoundToInt(size * _k);

        private void Rebuild()
        {
            var window = GetViewport().GetVisibleRect().Size;
            _k = Mathf.Max(1f, Mathf.Min(window.X / BaseWidth, window.Y / BaseHeight));
            if (_content != null)
            {
                Root.RemoveChild(_content); // at once, so old buttons can't be found by name
                _content.QueueFree();
            }
            _cards.Clear();
            _celebration = null;

            _content = Fill(new Control(), Root);
            var centre = Fill(new CenterContainer(), _content);
            var page = Box(new VBoxContainer(), 8);
            centre.AddChild(page);

            BuildHeader(page);

            string classId = SaveManager.Instance.SelectedClass;
            var columns = Box(new HBoxContainer(), ColumnGap);
            page.AddChild(columns);
            foreach (var branch in SkillTreeData.For(classId).GroupBy(n => n.Branch))
            {
                var column = Box(new VBoxContainer(), 0);
                column.CustomMinimumSize = new Vector2(Px(ColumnWidth), Px(24 + 5 * CardHeight + 4 * LinkHeight));
                columns.AddChild(column);
                column.AddChild(Text(branch.Key.ToUpperInvariant(), 18, MenuTheme.Cyan, centred: true));
                ColorRect link = null;
                foreach (var node in branch.OrderBy(n => n.RequiresPoints))
                {
                    if (_cards.Count > 0 && _cards[^1].Node.Branch == node.Branch)
                    {
                        link = new ColorRect
                        {
                            CustomMinimumSize = new Vector2(Px(6), Px(LinkHeight)),
                            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
                        };
                        column.AddChild(link);
                    }
                    var card = BuildCard(node, link);
                    _cards.Add(card);
                    column.AddChild(card.Panel);
                }
            }

            var footer = Box(new HBoxContainer(), 16);
            footer.Alignment = BoxContainer.AlignmentMode.Center;
            page.AddChild(footer);
            _reset = MakeButton("Reset", AskReset, Px(18));
            var done = MakeButton("Done", Done, Px(18));
            foreach (var button in new[] { _reset, done })
            {
                button.CustomMinimumSize = new Vector2(Px(180), Px(40));
                Pad(button, 6);
                footer.AddChild(button);
            }

            BuildConfirm();
            Update();
        }

        private void BuildHeader(VBoxContainer page)
        {
            var header = Box(new HBoxContainer(), 18);
            page.AddChild(header);

            var title = Box(new VBoxContainer(), 0);
            title.CustomMinimumSize = new Vector2(Px(ColumnWidth), 0);
            header.AddChild(title);
            title.AddChild(Text("SKILL TREE", 30, MenuTheme.Gold));
            title.AddChild(Text(ClassData.Find(SaveManager.Instance.SelectedClass).Name + ": permanent upgrades", 14, MenuTheme.Quiet));

            var points = Box(new VBoxContainer(), 0);
            points.CustomMinimumSize = new Vector2(Px(ColumnWidth), 0);
            header.AddChild(points);
            _spend = Text("", 26, MenuTheme.Gold, centred: true);
            _invested = Text("", 14, MenuTheme.Quiet, centred: true);
            points.AddChild(_spend);
            points.AddChild(_invested);

            var stage = Box(new VBoxContainer(), 4);
            stage.CustomMinimumSize = new Vector2(Px(ColumnWidth), 0);
            stage.Alignment = BoxContainer.AlignmentMode.Center;
            header.AddChild(stage);
            _progressText = Text("", 15, MenuTheme.Text, centred: true);
            stage.AddChild(_progressText);
            _progress = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, Px(14)) };
            _progress.AddThemeStyleboxOverride("background", MenuTheme.Box(MenuTheme.Panel, MenuTheme.Quiet.Darkened(0.4f), 1, 6, 0));
            _progress.AddThemeStyleboxOverride("fill", MenuTheme.Box(MenuTheme.Pink, MenuTheme.Gold, 1, 6, 0));
            stage.AddChild(_progress);
        }

        private Card BuildCard(SkillNodeDefinition node, ColorRect link)
        {
            var panel = new PanelContainer { CustomMinimumSize = new Vector2(Px(ColumnWidth), Px(CardHeight)) };
            var rows = Box(new VBoxContainer(), 1);
            panel.AddChild(rows);

            var top = Box(new HBoxContainer(), 8);
            rows.AddChild(top);
            string cost = node.CostPerRank == 1 ? "1 point" : $"{node.CostPerRank} points";
            var button = MakeButton($"{node.DisplayName}  ({cost}{(node.MaxRank > 1 ? " a rank" : "")})", () => Buy(node.Id), Px(15));
            button.Alignment = HorizontalAlignment.Left;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Pad(button, 3);
            top.AddChild(button);

            // Stats show a square per rank; abilities are one-offs, marked with a gold diamond.
            var pips = new List<Panel>();
            var pipRow = Box(new HBoxContainer(), 3);
            pipRow.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            top.AddChild(pipRow);
            if (node.IsAbility) pipRow.AddChild(Text("ABILITY", 12, MenuTheme.Gold));
            for (int i = 0; i < node.MaxRank; i++)
            {
                var holder = new Control { CustomMinimumSize = new Vector2(Px(node.IsAbility ? 20 : 12), Px(node.IsAbility ? 20 : 12)) };
                holder.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                float side = Px(node.IsAbility ? 14 : 12);
                var pip = new Panel { Size = Vector2.One * side, MouseFilter = Control.MouseFilterEnum.Ignore };
                pip.Position = (holder.CustomMinimumSize - pip.Size) / 2f;
                pip.PivotOffset = pip.Size / 2f;
                if (node.IsAbility) pip.Rotation = Mathf.Pi / 4f;
                holder.AddChild(pip);
                pipRow.AddChild(holder);
                pips.Add(pip);
            }

            rows.AddChild(Text(node.Description, 13, MenuTheme.Text));
            var reason = Text("", 12, MenuTheme.Quiet);
            rows.AddChild(reason);
            return new Card(node, panel, button, pips, reason, link);
        }

        private void BuildConfirm()
        {
            _confirm = Fill(new ColorRect { Color = new Color(0, 0, 0, 0.7f), Visible = false }, _content);
            var centre = Fill(new CenterContainer(), _confirm);
            var panel = new PanelContainer();
            centre.AddChild(panel);
            var rows = Box(new VBoxContainer(), 14);
            panel.AddChild(rows);
            rows.AddChild(Text("RESET THE TREE?", 26, MenuTheme.Gold, centred: true));
            _confirmText = Text("", 16, MenuTheme.Text, centred: true);
            rows.AddChild(_confirmText);
            var buttons = Box(new HBoxContainer(), 16);
            buttons.Alignment = BoxContainer.AlignmentMode.Center;
            rows.AddChild(buttons);
            foreach (var button in new[]
            {
                MakeButton("Yes, give them back", Reset, Px(18)),
                MakeButton("Cancel", () => _confirm.Visible = false, Px(18))
            })
            {
                button.CustomMinimumSize = new Vector2(Px(200), 0);
                buttons.AddChild(button);
            }
        }

        // ---- State ----

        private void Update()
        {
            var save = SaveManager.Instance;
            int invested = save.PointsInvested, available = save.AvailableSkillPoints;

            _spend.Text = available == 1 ? "1 point to spend" : $"{available} points to spend";
            _invested.Text = $"{invested} invested. Win a round for {SkillTreeData.PointsPerWin} more.";
            _reset.Disabled = invested == 0;

            int best = save.BestInvestment;
            var next = StageData.All.FirstOrDefault(s => s.PointsToUnlock > best);
            _progressText.Text = next == null ? "Every stage is open" : $"{best} / {next.PointsToUnlock} to open {next.Name}";
            _progress.MaxValue = next?.PointsToUnlock ?? 1;
            _progress.Value = next == null ? 1 : best;

            foreach (var card in _cards)
            {
                var node = card.Node;
                int rank = save.GetRank(node.Id);
                string why = SkillTreeData.WhyNot(node, rank, invested, available);
                bool maxed = rank >= node.MaxRank, locked = invested < node.RequiresPoints;

                card.Button.Disabled = why != null;
                card.Reason.Text = maxed ? (node.IsAbility ? "Unlocked" : "Maxed")
                    : why == null ? "Ready to buy"
                    : why.StartsWith("Costs") ? $"{why}: you have {available}" : why;
                card.Reason.AddThemeColorOverride("font_color",
                    maxed ? MenuTheme.Good : why == null ? MenuTheme.Cyan : locked ? MenuTheme.Bad : MenuTheme.Quiet);

                Color fill = node.IsAbility ? new Color("3d1638") : MenuTheme.Panel;
                Color border = node.IsAbility ? MenuTheme.Gold : MenuTheme.PanelLight.Lightened(0.15f);
                if (maxed) (fill, border) = (new Color("1d3a2c"), node.IsAbility ? MenuTheme.Gold : MenuTheme.Good);
                else if (locked) (fill, border) = (fill.Darkened(0.35f), border.Darkened(0.5f));
                var style = MenuTheme.Box(fill, border, node.IsAbility ? Px(3) : Px(1), Px(node.IsAbility ? 14 : 8), 0);
                (style.ContentMarginLeft, style.ContentMarginRight, style.ContentMarginTop, style.ContentMarginBottom) =
                    (Px(10), Px(10), Px(5), Px(4));
                card.Panel.AddThemeStyleboxOverride("panel", style);
                card.Button.AddThemeColorOverride("font_disabled_color", maxed ? MenuTheme.Good : MenuTheme.Quiet.Darkened(locked ? 0.25f : 0f));

                for (int i = 0; i < card.Pips.Count; i++)
                {
                    Color pip = i < rank ? MenuTheme.Gold : new Color("12081f");
                    card.Pips[i].AddThemeStyleboxOverride("panel",
                        MenuTheme.Box(pip, i < rank ? Colors.White : MenuTheme.Quiet.Darkened(0.3f), 1, 2, 0));
                }

                if (card.Link != null) card.Link.Color = locked ? MenuTheme.PanelLight : MenuTheme.Gold;
            }
        }

        /// <summary>A banner and a shower of confetti, which don't block anything and clear themselves.</summary>
        private void Celebrate(StageInfo stage)
        {
            _celebration?.QueueFree();
            var layer = Fill(new Control { MouseFilter = Control.MouseFilterEnum.Ignore }, _content);
            _celebration = layer;
            var window = GetViewport().GetVisibleRect().Size;

            var colours = new[] { MenuTheme.Gold, MenuTheme.Pink, MenuTheme.Cyan, MenuTheme.Good };
            for (int i = 0; i < 120; i++)
            {
                var bit = new ColorRect
                {
                    Color = colours[i % colours.Length],
                    Size = new Vector2(Px(8), Px(14)),
                    Position = new Vector2(GD.Randf() * window.X, -Px(20) - GD.Randf() * window.Y * 0.5f),
                    Rotation = GD.Randf() * Mathf.Tau,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                layer.AddChild(bit);
                var fall = bit.CreateTween();
                float seconds = 2f + GD.Randf() * 1.5f;
                fall.TweenProperty(bit, "position", bit.Position + new Vector2((GD.Randf() - 0.5f) * Px(200), window.Y * 1.6f), seconds);
                fall.Parallel().TweenProperty(bit, "rotation", bit.Rotation + (GD.Randf() - 0.5f) * 20f, seconds);
            }

            var centre = Fill(new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, layer);
            var banner = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            banner.AddThemeStyleboxOverride("panel", MenuTheme.Box(MenuTheme.Panel, MenuTheme.Gold, Px(6), Px(18), Px(28)));
            centre.AddChild(banner);
            var rows = Box(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 6);
            banner.AddChild(rows);
            rows.AddChild(Text("NEW STAGE OPEN!", 24, MenuTheme.Pink, centred: true));
            rows.AddChild(Text(stage.Name, 52, MenuTheme.Gold, centred: true));
            rows.AddChild(Text(stage.Tagline, 18, MenuTheme.Text, centred: true));

            var tween = layer.CreateTween();
            tween.TweenInterval(2.6f);
            tween.TweenProperty(layer, "modulate:a", 0f, 0.6f);
            tween.TweenCallback(Callable.From(layer.Hide));
            Sfx.Play(SoundId.RoundWon);
        }

        // ---- Small helpers ----

        private Label Text(string text, int size, Color color, bool centred = false) => MakeLabel(text, Px(size), color, centred);

        private T Box<T>(T box, float separation) where T : BoxContainer
        {
            box.AddThemeConstantOverride("separation", Px(separation));
            return box;
        }

        private static T Fill<T>(T control, Control parent) where T : Control
        {
            parent.AddChild(control);
            control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return control;
        }

        /// <summary>The theme's button styles with less padding, so five cards fit a column.</summary>
        private void Pad(Button button, float vertical)
        {
            foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
            {
                var style = (StyleBoxFlat)MenuTheme.Theme.GetStylebox(state, "Button").Duplicate();
                style.ContentMarginTop = style.ContentMarginBottom = Px(vertical);
                style.ContentMarginLeft = style.ContentMarginRight = Px(10);
                button.AddThemeStyleboxOverride(state, style);
            }
        }
    }
}
