using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Graphics and sound options, applied at once and kept between sessions.
    /// Opened from the title screen, and from the pause menu during a round.
    /// </summary>
    public partial class SettingsScreen : MenuScreen
    {
        private const int MasterBus = 0;

        private Action _onBack;
        private Button _back;
        private HSlider _volume;
        private Label _volumeValue;
        private readonly List<Action> _refresh = new();

        protected override void Build()
        {
            ProcessMode = ProcessModeEnum.Always; // usable while a round is paused

            var column = CentredColumn(640, 12);
            column.AddChild(MakeHeading("SETTINGS"));

            var graphics = Section(column, "GRAPHICS");
            Choice(graphics, "Window", () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v,
                ("Windowed", false), ("Fullscreen", true));
            Choice(graphics, "VSync", () => GameSettings.VSync, v => GameSettings.VSync = v,
                ("Off", false), ("On", true));
            Choice(graphics, "3D resolution", () => GameSettings.RenderScale, v => GameSettings.RenderScale = v,
                ("50%", 0.5f), ("67%", 0.67f), ("75%", 0.75f), ("100%", 1f));
            Choice(graphics, "Anti-aliasing", () => GameSettings.Msaa, v => GameSettings.Msaa = v,
                ("Off", 0), ("MSAA 2x", 2), ("MSAA 4x", 4));
            Choice(graphics, "Show FPS", () => GameSettings.ShowFps, v => GameSettings.ShowFps = v,
                ("Off", false), ("On", true));

            var sound = Section(column, "SOUND");
            var volumeRow = Row(sound, "Volume");
            _volume = new HSlider
            {
                MinValue = 0, MaxValue = 100, Step = 5,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            _volume.ValueChanged += OnVolumeChanged;
            volumeRow.AddChild(_volume);
            _volumeValue = MakeLabel("", 18);
            _volumeValue.CustomMinimumSize = new Vector2(56, 0);
            _volumeValue.HorizontalAlignment = HorizontalAlignment.Right;
            volumeRow.AddChild(_volumeValue);
            Choice(sound, "Mute (M)", () => AudioServer.IsBusMute(MasterBus), muted =>
            {
                AudioServer.SetBusMute(MasterBus, muted);
                Sfx.SaveSettings();
            }, ("Off", false), ("On", true));

            _back = MakeButton("Back", Close, 22);
            _back.CustomMinimumSize = new Vector2(240, 0);
            _back.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            column.AddChild(_back);
        }

        public void Open(Action onBack)
        {
            _onBack = onBack;
            Visible = true;
        }

        protected override void OnShown()
        {
            Refresh();
            _back.GrabFocus();
        }

        protected override bool OnEscape()
        {
            Sfx.Play(SoundId.Click);
            Close();
            return true;
        }

        // M mutes from anywhere, so keep the switch up to date.
        public override void _Process(double delta)
        {
            if (Visible) Refresh();
        }

        private void Close()
        {
            Visible = false;
            _onBack();
        }

        private void Refresh()
        {
            foreach (var refresh in _refresh) refresh();
            double percent = Mathf.Round(Sfx.Volume * 100f);
            _volume.SetValueNoSignal(percent);
            _volumeValue.Text = $"{percent}%";
        }

        private void OnVolumeChanged(double percent)
        {
            Sfx.Volume = (float)percent / 100f;
            Sfx.SaveSettings();
            _volumeValue.Text = $"{percent}%";
        }

        private static VBoxContainer Section(VBoxContainer column, string name)
        {
            var panel = new PanelContainer();
            panel.AddThemeStyleboxOverride("panel", MenuTheme.Box(MenuTheme.Panel, MenuTheme.Pink, 3, 12, 14));
            column.AddChild(panel);
            var rows = new VBoxContainer();
            rows.AddThemeConstantOverride("separation", 6);
            panel.AddChild(rows);
            rows.AddChild(MakeLabel(name, 18, MenuTheme.Cyan));
            return rows;
        }

        private static HBoxContainer Row(VBoxContainer rows, string name)
        {
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 36) };
            row.AddThemeConstantOverride("separation", 8);
            rows.AddChild(row);
            var label = MakeLabel(name, 18);
            label.CustomMinimumSize = new Vector2(170, 0);
            row.AddChild(label);
            return row;
        }

        /// <summary>A row of buttons of which the one matching the current value is lit.</summary>
        private void Choice<T>(VBoxContainer rows, string name, Func<T> current, Action<T> set, params (string Text, T Value)[] options)
        {
            var row = Row(rows, name);
            foreach (var (text, value) in options)
            {
                var button = MakeButton(text, () =>
                {
                    set(value);
                    Refresh();
                }, 16);
                button.ToggleMode = true;
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
                {
                    var box = (StyleBoxFlat)MenuTheme.Theme.GetStylebox(state, "Button").Duplicate();
                    box.SetContentMarginAll(5);
                    button.AddThemeStyleboxOverride(state, box);
                }
                row.AddChild(button);
                _refresh.Add(() => button.SetPressedNoSignal(EqualityComparer<T>.Default.Equals(current(), value)));
            }
        }
    }
}
