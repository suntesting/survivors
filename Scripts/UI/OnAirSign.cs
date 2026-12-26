using Godot;

namespace Survivors
{
    /// <summary>A studio's red "ON AIR" lamp, gently pulsing.</summary>
    public partial class OnAirSign : Control
    {
        private float _time, _sinceDraw;

        public OnAirSign()
        {
            CustomMinimumSize = new Vector2(168, 46);
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Process(double delta)
        {
            if (!IsVisibleInTree()) return;
            _time += (float)delta;
            _sinceDraw += (float)delta;
            if (_sinceDraw < 1f / 20f) return;
            _sinceDraw = 0f;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 3f);
            var red = new Color("ff2f45");
            DrawStyleBox(MenuTheme.Box(new Color(red, 0.10f + 0.12f * pulse), Colors.Transparent, 0, 16, 0),
                new Rect2(Vector2.Zero, Size).Grow(7f));
            DrawStyleBox(MenuTheme.Box(red.Darkened(0.55f - 0.2f * pulse), red, 3, 10, 0), new Rect2(Vector2.Zero, Size));
            DrawCircle(new Vector2(27f, Size.Y / 2f), 7f, red.Lightened(0.2f + 0.6f * pulse));
            DrawString(ThemeDB.FallbackFont, new Vector2(46f, Size.Y / 2f + 9f), "ON AIR",
                HorizontalAlignment.Left, -1, 26, MenuTheme.Text);
        }
    }
}
