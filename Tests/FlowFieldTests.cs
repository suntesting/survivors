using System;
using Xunit;

namespace Survivors.Tests
{
    public class FlowFieldTests
    {
        [Fact]
        public void OpenGround_HeadsStraightForTheTarget()
        {
            var field = new FlowField(10f);
            field.SetTarget(5.25f, 0.25f);
            var (x, z) = field.Direction(-5.25f, 0.25f);
            Assert.Equal(1f, x, 2);
            Assert.Equal(0f, z, 2);
            Assert.True(field.HasClearLine(-5f, 0f, 5f, 0f));
        }

        [Fact]
        public void Wall_IsWalkedAround()
        {
            var field = new FlowField(10f);
            field.Block(-0.5f, -10f, 0.5f, 6f, 0.4f); // gap only at the +Z end
            field.SetTarget(5f, 0f);
            Assert.False(field.HasClearLine(-5f, 0f, 5f, 0f));
            Assert.True(field.DistanceFrom(-5f, 0f) > 15f);

            float x = -5f, z = 0f;
            for (int i = 0; i < 400 && Distance(x, z, 5f, 0f) > 0.6f; i++)
            {
                var (dx, dz) = field.Direction(x, z);
                x += dx * 0.1f;
                z += dz * 0.1f;
                // Brushing the margin is fine; entering the wall itself is not.
                Assert.False(MathF.Abs(x) < 0.6f && z < 6.1f, $"walked into the wall at {x}, {z}");
            }
            Assert.True(Distance(x, z, 5f, 0f) <= 0.6f, $"stopped at {x}, {z}");
        }

        [Fact]
        public void SealedRoom_HasNoRoute()
        {
            var field = new FlowField(10f);
            field.Block(-0.5f, -10f, 0.5f, 10f, 0f);
            field.SetTarget(5f, 0f);
            Assert.True(float.IsPositiveInfinity(field.DistanceFrom(-5f, 0f)));
            Assert.Equal((0f, 0f), field.Direction(-5f, 0f));
        }

        [Fact]
        public void TargetPressedAgainstAnObstacle_CanStillBeReached()
        {
            var field = new FlowField(10f);
            field.Block(-1f, -1f, 1f, 1f, 0.5f);
            field.SetTarget(1.3f, 0f); // inside the margin
            Assert.True(field.DistanceFrom(-5f, 0f) < 15f);
        }

        [Fact]
        public void TargetInATightGap_StillMovesTheField()
        {
            var field = new FlowField(10f);
            field.Block(2f, -4f, 8f, 4f, 0f);
            field.SetTarget(-8f, 0f);
            field.SetTarget(5.6f, 0f); // no open ground within a metre
            Assert.True(field.DistanceFrom(9f, 0f) < 8f, "still leads to the old target");
        }

        private static float Distance(float ax, float az, float bx, float bz) =>
            MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
    }
}
