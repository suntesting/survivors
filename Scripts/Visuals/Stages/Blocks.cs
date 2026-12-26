using Godot;

namespace Survivors
{
    /// <summary>Shorthand for the blocks that scenery is made of. All sizes in metres, positions at the centre.</summary>
    public static class Blocks
    {
        /// <summary>A quarter turn: a round block standing on its side, along z or along x.</summary>
        public static readonly Vector3 AlongZ = new(Mathf.Pi / 2f, 0, 0), AlongX = new(0, 0, Mathf.Pi / 2f);

        public static LowPoly.Block Box(float x, float y, float z, float width, float height, float depth, Color color, float glow = 0f, Vector3 tilt = default) =>
            new(new Vector3(x, y, z), new Vector2(width, depth), new Vector2(width, depth), height, color, glow, 4, tilt);

        public static LowPoly.Block Taper(float x, float y, float z, Vector2 bottom, Vector2 top, float height, Color color, float glow = 0f, Vector3 tilt = default) =>
            new(new Vector3(x, y, z), bottom, top, height, color, glow, 4, tilt);

        /// <summary>Round, with a diameter each way.</summary>
        public static LowPoly.Block Oval(float x, float y, float z, Vector2 bottom, Vector2 top, float height, Color color, float glow = 0f, Vector3 tilt = default, int sides = 8) =>
            new(new Vector3(x, y, z), bottom, top, height, color, glow, sides, tilt);

        public static LowPoly.Block Round(float x, float y, float z, float bottom, float top, float height, Color color, float glow = 0f, Vector3 tilt = default, int sides = 8) =>
            Oval(x, y, z, Vector2.One * bottom, Vector2.One * top, height, color, glow, tilt, sides);
    }
}
