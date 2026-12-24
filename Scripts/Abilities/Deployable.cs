using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>Something the player puts on the ground: it pops up, works for a while, then folds away.</summary>
    public abstract partial class Deployable : Node3D
    {
        private const float PopSeconds = 0.25f;

        /// <summary>The player's damage multiplier when this was placed.</summary>
        public float Power = 1f;

        protected float Age { get; private set; }
        protected abstract float LifetimeSeconds { get; }

        protected abstract void Build();
        protected abstract void Work(float dt);

        public override void _Ready()
        {
            Build();
            Effects.Deploy(GetParent<Node3D>(), GlobalPosition);
            Scale = Vector3.One * 0.01f;
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            Age += dt;
            if (Age >= LifetimeSeconds)
            {
                Effects.Deploy(GetParent<Node3D>(), GlobalPosition);
                QueueFree();
                return;
            }

            float open = Mathf.Min(Age, LifetimeSeconds - Age) / PopSeconds;
            // Overshoots slightly at the end, for a springy pop.
            Scale = Vector3.One * (open >= 1f ? 1f : Mathf.Max(0.01f, open * (1f + 0.6f * (1f - open))));
            if (open >= 1f) Work(dt);
        }

        protected static Node3D Joint(Node3D parent, Vector3 position, params LowPoly.Block[] blocks)
        {
            var joint = new MeshInstance3D
            {
                Position = position,
                Mesh = LowPoly.Merge(new List<LowPoly.Block>(blocks)),
                MaterialOverride = LowPoly.BlockMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            parent.AddChild(joint);
            return joint;
        }

        protected static LowPoly.Block Block(float x, float y, float z, Vector2 bottom, Vector2 top, float height, Color color, float glow = 0f) =>
            new(new Vector3(x, y, z), bottom, top, height, color, glow);
    }
}
