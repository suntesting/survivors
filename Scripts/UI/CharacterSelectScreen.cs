using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>Pick a contestant. Those that aren't playable yet are shown but can't be picked.</summary>
    public partial class CharacterSelectScreen : MenuScreen
    {
        private const float CardWidth = 204f;

        private Action _onPlay, _onSkillTree, _onBack;
        private Button _play, _tree;
        private readonly List<(ClassInfo Info, PanelContainer Card, Button Button, Label Points)> _cards = new();

        protected override void Build()
        {
            var column = CentredColumn(0, 18);
            column.AddChild(MakeHeading("CHOOSE YOUR CONTESTANT"));

            var cards = MakeRow(12);
            column.AddChild(cards);
            foreach (var info in ClassData.All) cards.AddChild(MakeCard(info));

            var buttons = MakeRow(20);
            column.AddChild(buttons);
            Add(buttons, MakeButton("Back", Back, 22));
            _tree = Add(buttons, MakeButton("Skill Tree", () => { Visible = false; _onSkillTree(); }, 22));
            _play = Add(buttons, MakeButton("Choose Stage", () => { Visible = false; _onPlay(); }, 22));
        }

        public void Open(Action onPlay, Action onSkillTree, Action onBack)
        {
            (_onPlay, _onSkillTree, _onBack) = (onPlay, onSkillTree, onBack);
            Visible = true;
        }

        protected override void OnShown()
        {
            Refresh();
            _play.GrabFocus();
        }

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

        private static Button Add(Container row, Button button)
        {
            button.CustomMinimumSize = new Vector2(270, 50);
            row.AddChild(button);
            return button;
        }

        private PanelContainer MakeCard(ClassInfo info)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(CardWidth, 0) };
            var content = new VBoxContainer();
            content.AddThemeConstantOverride("separation", 6);
            card.AddChild(content);

            Control picture = info.Id == "soldier" ? new RigTurntable() : new ClassEmblem(info.Id);
            picture.CustomMinimumSize = new Vector2(CardWidth - 24, 190);
            content.AddChild(picture);

            var tagline = MakeLabel(info.Tagline, 15, info.Playable ? MenuTheme.Text : MenuTheme.Quiet, true);
            tagline.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tagline.VerticalAlignment = VerticalAlignment.Center;
            tagline.CustomMinimumSize = new Vector2(CardWidth - 24, 72);
            content.AddChild(tagline);
            content.AddChild(MakeLabel(info.Weapon, 16, MenuTheme.Cyan, true));
            var points = MakeLabel("", 14, MenuTheme.Quiet, true);
            content.AddChild(points);

            var button = MakeButton(info.Name, () =>
            {
                SaveManager.Instance.SelectClass(info.Id);
                Refresh();
            }, 18);
            button.Disabled = !info.Playable;
            content.AddChild(button);

            _cards.Add((info, card, button, points));
            return card;
        }

        private void Refresh()
        {
            var save = SaveManager.Instance;
            foreach (var (info, card, button, points) in _cards)
            {
                bool selected = info.Id == save.SelectedClass;
                card.AddThemeStyleboxOverride("panel", MenuTheme.Box(
                    selected ? MenuTheme.PanelLight : MenuTheme.Panel,
                    selected ? MenuTheme.Gold : info.Playable ? MenuTheme.Cyan : MenuTheme.Quiet.Darkened(0.55f),
                    selected ? 5 : 2, 12, 12));
                button.Text = $"{info.Name}\n{(selected ? "SELECTED" : info.Playable ? "Select" : "COMING SOON")}";
                points.Text = $"Points invested: {save.PointsInvestedIn(info.Id)}";
            }
            _tree.Text = $"Skill Tree ({save.AvailableSkillPoints} to spend)";
        }
    }
}
