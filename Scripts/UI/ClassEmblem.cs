using Godot;

namespace Survivors
{
    /// <summary>A simple drawn badge for a contestant who has no 3D model yet.</summary>
    public partial class ClassEmblem : Control
    {
        private readonly string _classId;

        public ClassEmblem(string classId)
        {
            _classId = classId;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            Vector2 c = Size / 2f;
            DrawCircle(c, 68f, MenuTheme.Night);
            DrawArc(c, 68f, 0f, Mathf.Tau, 48, MenuTheme.Quiet.Darkened(0.4f), 3f, true);
            // Muted, since they can't be picked yet.
            Color main = MenuTheme.Quiet, accent = MenuTheme.Quiet.Darkened(0.35f);

            void Shape(Color color, params float[] xy)
            {
                var points = new Vector2[xy.Length / 2];
                for (int i = 0; i < points.Length; i++) points[i] = c + new Vector2(xy[i * 2], xy[i * 2 + 1]);
                DrawColoredPolygon(points, color);
            }

            void Line(Color color, float width, float x1, float y1, float x2, float y2) =>
                DrawLine(c + new Vector2(x1, y1), c + new Vector2(x2, y2), color, width, true);

            switch (_classId)
            {
                case "pyro": // a flame
                    Shape(main, 0, -48, 14, -22, 24, -30, 34, 8, 26, 32, 0, 44, -26, 32, -34, 8, -26, -16, -14, -4);
                    Shape(accent, 2, -8, 16, 14, 14, 30, 0, 38, -14, 30, -16, 14);
                    break;
                case "huntress": // a drawn bow and arrow
                    DrawArc(c + new Vector2(-18, 0), 46f, -1.2f, 1.2f, 24, main, 7f, true);
                    Line(accent, 2f, -1, -43, -26, 0);
                    Line(accent, 2f, -26, 0, -1, 43);
                    Line(main, 4f, -30, 0, 36, 0);
                    Shape(main, 48, 0, 32, -10, 32, 10);
                    break;
                case "knight": // a shield and cross
                    Shape(main, -34, -38, 34, -38, 32, 8, 0, 46, -32, 8);
                    Line(accent, 10f, 0, -30, 0, 32);
                    Line(accent, 10f, -26, -12, 26, -12);
                    break;
                case "mercenary": // a stack of coin
                    DrawCircle(c + new Vector2(-12, 10), 28f, accent);
                    DrawCircle(c + new Vector2(10, -6), 30f, main);
                    DrawString(ThemeDB.FallbackFont, c + new Vector2(-1, 8), "$", HorizontalAlignment.Left, -1, 40, MenuTheme.Night);
                    break;
                default: // a star
                    Shape(main, 0, -42, 11, -13, 42, -13, 17, 6, 26, 36, 0, 18, -26, 36, -17, 6, -42, -13, -11, -13);
                    break;
            }
        }
    }
}
