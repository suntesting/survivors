using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// The level-up popup: three prize cards, picked by click or keys 1 to 3. Stays
    /// interactive while the game is paused (ProcessMode.Always) since showing this
    /// IS what pauses the game. Cards can't be picked for the first moment, so that
    /// a player who is busy shooting doesn't take one by accident.
    /// </summary>
    public partial class UpgradeChoiceUI : CanvasLayer
    {
        private const float LockSeconds = 0.35f;
        private const float CardWidth = 300f, CardHeight = 300f;

        private static readonly Color[] CardColors = { MenuTheme.Cyan, MenuTheme.Gold, MenuTheme.Pink };

        private readonly List<(Button Button, UpgradeDefinition Choice)> _cards = new();
        private HBoxContainer _row;
        private Action<UpgradeDefinition> _onChosen;
        private float _lockRemaining;
        private bool _justChosen;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;

            var shade = new ColorRect { Color = new Color(MenuTheme.Night, 0.78f), Theme = MenuTheme.Theme };
            shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddChild(shade);

            var center = new CenterContainer();
            center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            shade.AddChild(center);

            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", 22);
            center.AddChild(column);

            column.AddChild(Text("PICK YOUR PRIZE!", 56, MenuTheme.Gold));
            _row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _row.AddThemeConstantOverride("separation", 24);
            column.AddChild(_row);
            column.AddChild(Text("Click a card, or press 1, 2 or 3", 18, MenuTheme.Quiet));

            Visible = false;
        }

        public void ShowChoices(List<UpgradeDefinition> choices, Action<UpgradeDefinition> onChosen)
        {
            _onChosen = onChosen;

            foreach (Node child in _row.GetChildren())
            {
                _row.RemoveChild(child);
                child.QueueFree();
            }
            _cards.Clear();
            for (int i = 0; i < choices.Count; i++) AddCard(i, choices[i]);

            _lockRemaining = LockSeconds;
            Visible = true;
            // The fanfare is for the level; further offers in the same run only chime.
            if (!_justChosen) Sfx.Play(SoundId.LevelUp);
            Sfx.Play(SoundId.UpgradeOffer);
        }

        public override void _Process(double delta)
        {
            if (!Visible || _lockRemaining <= 0f) return;
            _lockRemaining -= (float)delta;
            if (_lockRemaining > 0f) return;
            foreach (var (button, _) in _cards) button.Disabled = false;
        }

        public override void _Input(InputEvent @event)
        {
            if (!Visible || @event is not InputEventKey { Pressed: true, Echo: false } key) return;
            int index = key.Keycode switch
            {
                Key.Key1 or Key.Kp1 => 0,
                Key.Key2 or Key.Kp2 => 1,
                Key.Key3 or Key.Kp3 => 2,
                _ => -1
            };
            if (index < 0 || index >= _cards.Count) return;
            GetViewport().SetInputAsHandled();
            if (_lockRemaining <= 0f) OnButtonPressed(_cards[index].Choice);
        }

        private void AddCard(int index, UpgradeDefinition choice)
        {
            Color color = CardColors[index % CardColors.Length];
            // The holder keeps the card's place in the row while the card itself pops in.
            var holder = new Control { CustomMinimumSize = new Vector2(CardWidth, CardHeight) };
            _row.AddChild(holder);

            var button = new Button
            {
                Text = choice.Description,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                FocusMode = Control.FocusModeEnum.None, // or Space, the dodge key, would pick it
                Disabled = true,
                Size = new Vector2(CardWidth, CardHeight),
                PivotOffset = new Vector2(CardWidth, CardHeight) / 2f,
                Scale = Vector2.One * 0.6f,
                Modulate = new Color(1, 1, 1, 0)
            };
            var face = Face(MenuTheme.Panel, color);
            button.AddThemeStyleboxOverride("normal", face);
            button.AddThemeStyleboxOverride("disabled", face);
            button.AddThemeStyleboxOverride("hover", Face(MenuTheme.PanelLight, Colors.White));
            button.AddThemeStyleboxOverride("pressed", Face(color.Darkened(0.5f), Colors.White));
            button.AddThemeFontSizeOverride("font_size", 22);
            foreach (string state in new[] { "font_color", "font_disabled_color", "font_hover_color", "font_pressed_color" })
            {
                button.AddThemeColorOverride(state, MenuTheme.Text);
            }
            button.Pressed += () => OnButtonPressed(choice);
            holder.AddChild(button);

            var number = Text((index + 1).ToString(), 30, color);
            number.Position = new Vector2(0, 14);
            number.Size = new Vector2(CardWidth, 40);
            button.AddChild(number);

            var name = Text(choice.DisplayName.ToUpperInvariant(), 28, color);
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            name.VerticalAlignment = VerticalAlignment.Center;
            name.Position = new Vector2(14, 62);
            name.Size = new Vector2(CardWidth - 28, 100);
            button.AddChild(name);

            var reveal = button.CreateTween();
            reveal.TweenInterval(index * 0.07f);
            reveal.TweenProperty(button, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            reveal.Parallel().TweenProperty(button, "modulate:a", 1f, 0.15f);

            _cards.Add((button, choice));
        }

        // The description sits in the lower part of the card, under the name.
        private static StyleBoxFlat Face(Color fill, Color border)
        {
            var box = MenuTheme.Box(fill, border, 4, 16, 18);
            box.ContentMarginTop = 170;
            return box;
        }

        private static Label Text(string text, int size, Color color)
        {
            var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", MenuTheme.Night);
            label.AddThemeConstantOverride("outline_size", 6);
            return label;
        }

        private void OnButtonPressed(UpgradeDefinition choice)
        {
            Visible = false;
            _justChosen = true;
            _onChosen?.Invoke(choice); // shows the next offer at once, if there is one
            _justChosen = false;
        }
    }
}
