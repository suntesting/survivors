using Godot;

namespace Survivors
{
    /// <summary>
    /// The TV studio behind the menus: sweeping spotlights over a lit floor, framed
    /// by chasing marquee bulbs. A few flat polygons and circles, redrawn 30 times
    /// a second only while on screen.
    /// </summary>
    public partial class ShowBackdrop : Control
    {
        private const float BulbSpacing = 38f, BulbInset = 11f, RedrawSeconds = 1f / 30f;

        /// <summary>How strong the spotlights are; the title screen turns them up.</summary>
        public float BeamStrength = 0.09f;

        private float _time, _sinceDraw;

        public ShowBackdrop() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Process(double delta)
        {
            if (!IsVisibleInTree()) return;
            _time += (float)delta;
            _sinceDraw += (float)delta;
            if (_sinceDraw < RedrawSeconds) return;
            _sinceDraw = 0f;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 size = Size;
            DrawRect(new Rect2(Vector2.Zero, size), MenuTheme.Night);

            // The stage floor, brighter towards the front.
            float horizon = size.Y * 0.68f;
            Color far = new(MenuTheme.Panel, 0f), near = MenuTheme.PanelLight.Darkened(0.2f);
            DrawPolygon(new[] { new Vector2(0, horizon), new Vector2(size.X, horizon), size, new Vector2(0, size.Y) },
                new[] { far, far, near, near });

            var colors = new[] { MenuTheme.Pink, MenuTheme.Cyan, MenuTheme.Gold, MenuTheme.Pink };
            for (int i = 0; i < colors.Length; i++)
            {
                var from = new Vector2(size.X * (0.08f + 0.28f * i), -10f);
                float angle = Mathf.Sin(_time * (0.35f + 0.07f * i) + i * 1.9f) * 0.45f;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                var across = new Vector2(direction.Y, -direction.X);
                Vector2 to = from + direction * size.Y * 1.1f;
                Color bright = new(colors[i], BeamStrength), faded = new(colors[i], 0f);
                DrawPolygon(new[] { from - across * 8f, from + across * 8f, to + across * 110f, to - across * 110f },
                    new[] { bright, bright, faded, faded });
                DrawCircle(from + new Vector2(0, 14f), 9f, new Color(colors[i], 0.8f));
            }

            DrawBulbs(size);
        }

        private void DrawBulbs(Vector2 size)
        {
            float width = size.X - BulbInset * 2f, height = size.Y - BulbInset * 2f;
            int across = Mathf.Max(1, Mathf.RoundToInt(width / BulbSpacing));
            int down = Mathf.Max(1, Mathf.RoundToInt(height / BulbSpacing));
            int step = (int)(_time * 5f);
            int index = 0;

            void Bulb(float x, float y)
            {
                bool lit = (index++ + step) % 3 == 0;
                var at = new Vector2(BulbInset + x, BulbInset + y);
                if (lit) DrawCircle(at, 8f, new Color(MenuTheme.Gold, 0.22f));
                DrawCircle(at, 3.5f, lit ? MenuTheme.Gold : MenuTheme.Gold.Darkened(0.65f));
            }

            // Clockwise, so the light runs round the frame.
            for (int i = 0; i < across; i++) Bulb(width * i / across, 0);
            for (int i = 0; i < down; i++) Bulb(width, height * i / down);
            for (int i = 0; i < across; i++) Bulb(width - width * i / across, height);
            for (int i = 0; i < down; i++) Bulb(0, height - height * i / down);
        }
    }
}
