using System;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class ArenaLayoutTests
    {
        [Fact]
        public void Props_StayInsideTheWalls_AndClearOfThePlayerStart()
        {
            foreach (var prop in ArenaLayout.Props)
            {
                Assert.True(Math.Abs(prop.X) + prop.SizeX / 2 < ArenaLayout.HalfSize, $"{prop} crosses the wall");
                Assert.True(Math.Abs(prop.Z) + prop.SizeZ / 2 < ArenaLayout.HalfSize, $"{prop} crosses the wall");
                Assert.True(Math.Max(Math.Abs(prop.X) - prop.SizeX / 2, Math.Abs(prop.Z) - prop.SizeZ / 2) > 3f, $"{prop} crowds the start");
            }
        }

        [Fact]
        public void Props_DoNotOverlap()
        {
            var props = ArenaLayout.Props;
            for (int i = 0; i < props.Count; i++)
            {
                for (int j = i + 1; j < props.Count; j++)
                {
                    bool overlap = Math.Abs(props[i].X - props[j].X) < (props[i].SizeX + props[j].SizeX) / 2
                        && Math.Abs(props[i].Z - props[j].Z) < (props[i].SizeZ + props[j].SizeZ) / 2;
                    Assert.False(overlap, $"{props[i]} overlaps {props[j]}");
                }
            }
        }

        [Theory]
        [InlineData(ArenaLayout.WalkMargin)]
        [InlineData(ArenaLayout.WideWalkMargin)] // brutes need wider gaps
        public void EveryOpenSpot_CanReachThePlayer(float margin)
        {
            var field = ArenaLayout.BuildFlowField(margin);
            field.SetTarget(0f, 0f);
            int open = 0;
            for (float x = -23.75f; x < 24f; x += 0.5f)
            {
                for (float z = -23.75f; z < 24f; z += 0.5f)
                {
                    if (!field.IsFree(x, z)) continue;
                    open++;
                    Assert.False(float.IsPositiveInfinity(field.DistanceFrom(x, z)), $"{x}, {z} is sealed off");
                }
            }
            Assert.True(open > 5000, $"only {open} open cells: the arena is too cluttered");
        }

        [Theory]
        [InlineData(ArenaLayout.WalkMargin)]
        [InlineData(ArenaLayout.WideWalkMargin)]
        public void Gates_HaveRoomToEnter_AndAWayToTheMiddle(float margin)
        {
            var field = ArenaLayout.BuildFlowField(margin);
            field.SetTarget(0f, 0f);
            foreach (var (x, z) in ArenaLayout.Gates)
            {
                for (float along = -ArenaLayout.GateSpread; along <= ArenaLayout.GateSpread; along += 0.4f)
                {
                    var (gx, gz) = x == 0f ? (along, z) : (x, along);
                    Assert.True(field.IsFree(gx, gz) && !float.IsPositiveInfinity(field.DistanceFrom(gx, gz)), $"blocked at {gx}, {gz}");
                }
            }
        }

        [Fact]
        public void LowCover_LetsShotsOver_AndTallCoverStopsThem()
        {
            const float bulletRadius = 0.12f;
            foreach (PropKind kind in Enum.GetValues<PropKind>())
            {
                float height = ArenaLayout.SizeOf(kind).Height;
                Assert.True(height < ArenaLayout.ShotHeight - bulletRadius || height > ArenaLayout.ShotHeight + bulletRadius, $"{kind} only half-blocks shots");
            }
            Assert.Contains(ArenaLayout.Props, p => p.Height < ArenaLayout.ShotHeight);
            Assert.Contains(ArenaLayout.Props, p => p.Height > ArenaLayout.ShotHeight);
        }
    }
}
