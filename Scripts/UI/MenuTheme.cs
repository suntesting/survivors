using Godot;

namespace Survivors
{
    /// <summary>Colours and control styles shared by every screen: a loud, neon game-show look.</summary>
    public static class MenuTheme
    {
        public static readonly Color Night = new("12081f"), Panel = new("22103a"), PanelLight = new("371a5c"),
            Gold = new("ffc83d"), Pink = new("ff3d8b"), Cyan = new("38e1ff"), Text = new("fff6e6"),
            Quiet = new("b3a3c9"), Good = new("7fe08a"), Bad = new("ff7a5c");

        private static Theme _theme;

        /// <summary>Assign to the top Control of a screen; everything inside inherits it.</summary>
        public static Theme Theme => _theme ??= Build();

        public static StyleBoxFlat Box(Color fill, Color border, int borderWidth = 2, int corner = 8, int padding = 12)
        {
            var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
            box.SetBorderWidthAll(borderWidth);
            box.SetCornerRadiusAll(corner);
            box.SetContentMarginAll(padding);
            return box;
        }

        private static Theme Build()
        {
            var theme = new Theme { DefaultFontSize = 18 };
            theme.SetColor("font_color", "Label", Text);
            theme.SetStylebox("panel", "PanelContainer", Box(Panel, Pink, 3, 12, 24));
            theme.SetStylebox("normal", "Button", Box(PanelLight, Cyan));
            theme.SetStylebox("hover", "Button", Box(Pink.Darkened(0.25f), Gold));
            theme.SetStylebox("pressed", "Button", Box(Pink, Gold));
            theme.SetStylebox("focus", "Button", Box(Colors.Transparent, Gold));
            theme.SetStylebox("disabled", "Button", Box(Panel.Darkened(0.2f), Quiet.Darkened(0.5f)));
            theme.SetColor("font_color", "Button", Text);
            theme.SetColor("font_hover_color", "Button", Gold);
            theme.SetColor("font_disabled_color", "Button", Quiet.Darkened(0.3f));
            // Toggle buttons (settings, round length) stay lit while chosen.
            theme.SetStylebox("hover_pressed", "Button", Box(Pink, Gold));
            theme.SetColor("font_pressed_color", "Button", Colors.White);
            theme.SetColor("font_hover_pressed_color", "Button", Colors.White);
            theme.SetColor("font_focus_color", "Button", Text);
            theme.SetStylebox("slider", "HSlider", Box(PanelLight, Cyan, 1, 5, 5));
            theme.SetStylebox("grabber_area", "HSlider", Box(Pink, Pink, 0, 5, 5));
            theme.SetStylebox("grabber_area_highlight", "HSlider", Box(Gold, Gold, 0, 5, 5));
            theme.SetStylebox("background", "ProgressBar", Box(Night, Quiet.Darkened(0.4f), 1, 4, 0));
            theme.SetStylebox("fill", "ProgressBar", Box(Gold, Gold, 0, 4, 0));
            return theme;
        }
    }
}
