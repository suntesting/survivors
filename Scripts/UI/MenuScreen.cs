using Godot;
using System;

namespace Survivors
{
    /// <summary>
    /// Base for the full-window screens. Fills the window with a backdrop and holds
    /// the content in Root, which has the shared theme. Hidden until shown.
    /// </summary>
    public abstract partial class MenuScreen : CanvasLayer
    {
        /// <summary>Full-window control to put the screen's content in.</summary>
        protected Control Root { get; private set; }

        public override void _Ready()
        {
            Root = new Control { Theme = MenuTheme.Theme };
            Root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(Root);
            var backdrop = new ColorRect { Color = MenuTheme.Night };
            backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            Root.AddChild(backdrop);
            Build();
            Visible = false;
        }

        /// <summary>Creates the content, once.</summary>
        protected abstract void Build();

        /// <summary>A button that clicks. Runs the action after the sound starts.</summary>
        protected static Button MakeButton(string text, Action pressed, int fontSize = 20)
        {
            var button = new Button { Text = text };
            button.AddThemeFontSizeOverride("font_size", fontSize);
            button.Pressed += () =>
            {
                Sfx.Play(SoundId.Click);
                pressed();
            };
            return button;
        }

        protected static Label MakeLabel(string text, int fontSize = 18, Color? color = null, bool centred = false)
        {
            var label = new Label { Text = text, HorizontalAlignment = centred ? HorizontalAlignment.Center : HorizontalAlignment.Left };
            label.AddThemeFontSizeOverride("font_size", fontSize);
            label.AddThemeColorOverride("font_color", color ?? MenuTheme.Text);
            return label;
        }

        /// <summary>A column in the middle of the window.</summary>
        protected VBoxContainer CentredColumn(float width)
        {
            var centre = new CenterContainer();
            centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            Root.AddChild(centre);
            var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
            column.AddThemeConstantOverride("separation", 14);
            centre.AddChild(column);
            return column;
        }
    }
}
