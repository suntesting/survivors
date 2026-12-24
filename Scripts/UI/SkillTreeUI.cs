using Godot;
using System;

namespace Survivors
{
    /// <summary>
    /// Between-rounds skill tree spend/allocate screen (GDD section 7). Shown
    /// before the first round and again after every round ends; the "Start Run"
    /// button hands control back to Main to build a fresh arena. Built entirely
    /// via code -- see PlayerController.cs for why the alpha avoids hand-authored
    /// .tscn scene files.
    ///
    /// Each node row shows its name/description/rank and a "+" button that spends
    /// one point via SaveManager.TrySpendPoint. Rows refresh from SaveManager
    /// whenever it reports the point total changed, so rank/afford state always
    /// matches what's actually saved.
    /// </summary>
    public partial class SkillTreeUI : CanvasLayer
    {
        private Label _pointsLabel;
        private VBoxContainer _nodeList;
        private Button _startButton;
        private Action _onStartRequested;

        private readonly System.Collections.Generic.Dictionary<string, Label> _rankLabelsByNodeId = new();
        private readonly System.Collections.Generic.Dictionary<string, Button> _buttonsByNodeId = new();

        public override void _Ready()
        {
            var margin = new MarginContainer
            {
                AnchorLeft = 0.2f,
                AnchorRight = 0.8f,
                AnchorTop = 0.1f,
                AnchorBottom = 0.9f
            };
            AddChild(margin);

            var panel = new Panel();
            margin.AddChild(panel);

            var outer = new VBoxContainer
            {
                AnchorLeft = 0f,
                AnchorRight = 1f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                OffsetLeft = 20,
                OffsetRight = -20,
                OffsetTop = 20,
                OffsetBottom = -20
            };
            panel.AddChild(outer);

            var title = new Label { Text = "Skill Tree" };
            outer.AddChild(title);

            _pointsLabel = new Label { Text = "Skill points: 0" };
            outer.AddChild(_pointsLabel);

            outer.AddChild(new HSeparator());

            _nodeList = new VBoxContainer();
            outer.AddChild(_nodeList);
            BuildNodeRows();

            outer.AddChild(new HSeparator());

            _startButton = new Button { Text = "Start Run" };
            _startButton.Pressed += OnStartPressed;
            outer.AddChild(_startButton);
            outer.AddChild(BuildVolumeRow());

            SaveManager.Instance.SkillPointsChanged += OnSkillPointsChanged;
            RefreshAll();

            Visible = false;
        }

        /// <summary>Shows the screen and stores the callback to invoke when "Start Run" is pressed.</summary>
        public void Open(Action onStartRequested)
        {
            _onStartRequested = onStartRequested;
            RefreshAll();
            Visible = true;
        }

        private static HBoxContainer BuildVolumeRow()
        {
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = "Volume (M mutes)" });
            var slider = new HSlider
            {
                MinValue = 0,
                MaxValue = 1,
                Step = 0.05,
                Value = Sfx.Volume,
                CustomMinimumSize = new Vector2(220, 0),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                FocusMode = Control.FocusModeEnum.None
            };
            slider.ValueChanged += value => Sfx.Volume = (float)value;
            slider.DragEnded += _ =>
            {
                Sfx.Play(SoundId.Shot); // hear the new level
                Sfx.SaveSettings();
            };
            row.AddChild(slider);
            return row;
        }

        private void BuildNodeRows()
        {
            foreach (var node in SkillTreeData.AllNodes)
            {
                var row = new HBoxContainer();
                _nodeList.AddChild(row);

                var info = new Label
                {
                    Text = $"{node.DisplayName} -- {node.Description} (cost {node.CostPerRank}/rank)",
                    CustomMinimumSize = new Vector2(420, 0)
                };
                row.AddChild(info);

                var rankLabel = new Label { Text = $"0 / {node.MaxRank}" };
                row.AddChild(rankLabel);
                _rankLabelsByNodeId[node.Id] = rankLabel;

                var addButton = new Button { Text = "+" };
                addButton.Pressed += () => OnAddPressed(node.Id);
                row.AddChild(addButton);
                _buttonsByNodeId[node.Id] = addButton;
            }
        }

        private void OnAddPressed(string nodeId)
        {
            Sfx.Play(SoundId.Click);
            SaveManager.Instance.TrySpendPoint(nodeId);
            // SkillPointsChanged fires on success and drives RefreshAll(); a failed
            // spend (can't afford / already maxed) is a silent no-op for now.
        }

        private void OnSkillPointsChanged(int available)
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            _pointsLabel.Text = $"Skill points: {SaveManager.Instance.AvailableSkillPoints}";

            foreach (var node in SkillTreeData.AllNodes)
            {
                int rank = SaveManager.Instance.GetRank(node.Id);
                _rankLabelsByNodeId[node.Id].Text = $"{rank} / {node.MaxRank}";

                bool maxed = rank >= node.MaxRank;
                bool canAfford = SaveManager.Instance.AvailableSkillPoints >= node.CostPerRank;
                _buttonsByNodeId[node.Id].Disabled = maxed || !canAfford;
                _buttonsByNodeId[node.Id].Text = maxed ? "MAX" : "+";
            }
        }

        private void OnStartPressed()
        {
            Sfx.Play(SoundId.Click);
            Visible = false;
            _onStartRequested?.Invoke();
        }
    }
}
