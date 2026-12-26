using Godot;
using System;

namespace Survivors
{
    /// <summary>The first screen: Start, Settings, Quit.</summary>
    public partial class TitleScreen : MenuScreen
    {
        private Action _onStart, _onSettings;
        private Button _start;

        protected override Control MakeBackdrop() => new ShowBackdrop { BeamStrength = 0.22f };

        protected override void Build()
        {
            var column = CentredColumn(720, 10);
            column.AddChild(new OnAirSign());

            var title = MakeLabel("SURVIVORS", 118, MenuTheme.Gold, true);
            title.AddThemeFontOverride("font", new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 1.1f });
            title.AddThemeColorOverride("font_outline_color", MenuTheme.Pink);
            title.AddThemeConstantOverride("outline_size", 20);
            title.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.6f));
            title.AddThemeConstantOverride("shadow_offset_x", 0);
            title.AddThemeConstantOverride("shadow_offset_y", 10);
            title.AddThemeConstantOverride("shadow_outline_size", 20);
            column.AddChild(title);
            column.AddChild(MakeLabel("THE DEADLIEST GAME SHOW ON TELEVISION", 24, MenuTheme.Cyan, true));
            column.AddChild(MakeLabel("Stay alive.  Win big.", 18, MenuTheme.Quiet, true));
            column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });

            var buttons = new VBoxContainer
            {
                CustomMinimumSize = new Vector2(320, 0),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
            };
            buttons.AddThemeConstantOverride("separation", 12);
            column.AddChild(buttons);
            _start = MakeButton("Start", () => { Visible = false; _onStart(); }, 28);
            buttons.AddChild(_start);
            buttons.AddChild(MakeButton("Settings", () => { Visible = false; _onSettings(); }, 22));
            buttons.AddChild(MakeButton("Quit", () => GetTree().Quit(), 22));
        }

        public void Open(Action onStart, Action onSettings)
        {
            (_onStart, _onSettings) = (onStart, onSettings);
            Visible = true;
        }

        protected override void OnShown() => _start.GrabFocus();
    }
}
