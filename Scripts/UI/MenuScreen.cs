using Godot;
using System;

namespace Survivors
{
    /// <summary>
    /// Base for the full-window screens. Fills the window with a studio backdrop and
    /// holds the content in Root, which has the shared theme. Screens are laid out
    /// for 1152x648 and scaled to fit the window. Esc calls OnEscape. Hidden until shown.
    /// </summary>
    public abstract partial class MenuScreen : CanvasLayer
    {
        private static readonly Vector2 DesignSize = new(1152, 648);

        /// <summary>Full-window control to put the screen's content in.</summary>
        protected Control Root { get; private set; }

        public override void _Ready()
        {
            Root = new Control { Theme = MenuTheme.Theme };
            AddChild(Root);
            var backdrop = MakeBackdrop();
            backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            Root.AddChild(backdrop);
            Build();
            Visible = false;
            VisibilityChanged += OnVisibilityChanged;
            GetViewport().SizeChanged += FitWindow;
            FitWindow();
        }

        /// <summary>Creates the content, once.</summary>
        protected abstract void Build();

        protected virtual Control MakeBackdrop() => new ShowBackdrop();

        /// <summary>Called each time the screen appears.</summary>
        protected virtual void OnShown() { }

        /// <summary>Esc was pressed. Return true if the screen did something with it.</summary>
        protected virtual bool OnEscape() => false;

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!Visible || !@event.IsActionPressed("ui_cancel")) return;
            var viewport = GetViewport();
            if (OnEscape()) viewport.SetInputAsHandled();
        }

        private void FitWindow()
        {
            Vector2 window = GetViewport().GetVisibleRect().Size;
            float scale = Mathf.Min(window.X / DesignSize.X, window.Y / DesignSize.Y);
            if (scale <= 0f) return; // minimised
            Scale = new Vector2(scale, scale);
            Root.Size = window / scale;
        }

        private void OnVisibilityChanged()
        {
            if (Visible)
            {
                OnShown();
                return;
            }
            var focused = GetViewport().GuiGetFocusOwner();
            if (focused != null && Root.IsAncestorOf(focused)) focused.ReleaseFocus();
        }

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

        /// <summary>A screen heading with a neon outline.</summary>
        protected static Label MakeHeading(string text, int fontSize = 40)
        {
            var label = MakeLabel(text, fontSize, MenuTheme.Gold, true);
            label.AddThemeColorOverride("font_outline_color", MenuTheme.Pink.Darkened(0.35f));
            label.AddThemeConstantOverride("outline_size", fontSize / 5);
            return label;
        }

        /// <summary>A row of things, centred.</summary>
        protected static HBoxContainer MakeRow(int separation = 14)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", separation);
            return row;
        }

        /// <summary>A column in the middle of the window.</summary>
        protected VBoxContainer CentredColumn(float width, int separation = 14)
        {
            var centre = new CenterContainer();
            centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            Root.AddChild(centre);
            var column = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
            column.AddThemeConstantOverride("separation", separation);
            centre.AddChild(column);
            return column;
        }
    }
}
