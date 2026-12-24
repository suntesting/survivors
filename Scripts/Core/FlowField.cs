using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Pathfinding for a whole horde at once: one search outwards from the player
    /// gives every cell its walking distance, and each enemy just heads downhill.
    /// The cost doesn't grow with the number of enemies. No Godot dependency, so
    /// it's unit-tested in Tests/FlowFieldTests.cs.
    /// </summary>
    public sealed class FlowField
    {
        private const float CellSize = 0.5f;
        private const float Diagonal = 1.41421356f;

        private readonly float _halfSize;
        private readonly int _size;
        private readonly bool[] _blocked;
        private readonly float[] _distance;
        private readonly PriorityQueue<int, float> _open = new();
        private int _targetCell = -1;

        public FlowField(float halfSize)
        {
            _halfSize = halfSize;
            _size = (int)MathF.Round(halfSize * 2f / CellSize);
            _blocked = new bool[_size * _size];
            _distance = new float[_size * _size];
            Array.Fill(_distance, float.PositiveInfinity);
        }

        /// <summary>Blocks a rectangle, plus a margin so that walkers of that radius don't clip it.</summary>
        public void Block(float minX, float minZ, float maxX, float maxZ, float margin)
        {
            for (int cell = 0; cell < _blocked.Length; cell++)
            {
                var (x, z) = Center(cell);
                if (x > minX - margin && x < maxX + margin && z > minZ - margin && z < maxZ + margin) _blocked[cell] = true;
            }
        }

        public bool IsFree(float x, float z)
        {
            int cell = CellAt(x, z);
            return cell >= 0 && !_blocked[cell];
        }

        /// <summary>Walking distance to the target, or infinity if there's no way there.</summary>
        public float DistanceFrom(float x, float z)
        {
            int cell = CellAt(x, z);
            return cell < 0 ? float.PositiveInfinity : _distance[cell] * CellSize;
        }

        /// <summary>Points the field at a new target. Does nothing while the target stays in the same cell.</summary>
        public void SetTarget(float x, float z)
        {
            // The target may stand in a gap too tight for these walkers, so look
            // as far as it takes: stale directions would lead to its old position.
            int cell = -1;
            for (int reach = 2; cell < 0 && reach <= _size; reach *= 2) cell = NearestFree(x, z, reach);
            if (cell < 0 || cell == _targetCell) return;
            _targetCell = cell;

            Array.Fill(_distance, float.PositiveInfinity);
            _open.Clear();
            _distance[cell] = 0f;
            _open.Enqueue(cell, 0f);
            while (_open.TryDequeue(out int current, out float distance))
            {
                if (distance > _distance[current]) continue; // already reached by a shorter route
                foreach (var (next, step) in Neighbours(current))
                {
                    float candidate = distance + step;
                    if (candidate >= _distance[next]) continue;
                    _distance[next] = candidate;
                    _open.Enqueue(next, candidate);
                }
            }
        }

        /// <summary>Unit direction to walk from here to reach the target, or (0, 0) if there's no route or it has arrived.</summary>
        public (float X, float Z) Direction(float x, float z)
        {
            int cell = NearestFree(x, z);
            if (cell < 0 || cell == _targetCell || float.IsPositiveInfinity(_distance[cell])) return (0f, 0f);

            // Look a few cells ahead for a smoother path than cell-to-cell steps.
            // Only where the way is straight, or walkers would clip corners.
            for (int i = 0; i < 4; i++)
            {
                int best = cell;
                foreach (var (next, _) in Neighbours(cell))
                {
                    if (_distance[next] < _distance[best]) best = next;
                }
                var (nextX, nextZ) = Center(best);
                if (i > 0 && !HasClearLine(x, z, nextX, nextZ)) break;
                cell = best;
            }

            var (toX, toZ) = Center(cell);
            float dx = toX - x, dz = toZ - z;
            float length = MathF.Sqrt(dx * dx + dz * dz);
            return length < 0.001f ? (0f, 0f) : (dx / length, dz / length);
        }

        /// <summary>True if a walker could go straight from one point to the other.</summary>
        public bool HasClearLine(float fromX, float fromZ, float toX, float toZ)
        {
            float dx = toX - fromX, dz = toZ - fromZ;
            int steps = (int)(MathF.Sqrt(dx * dx + dz * dz) / (CellSize / 2f)) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                if (!IsFree(fromX + dx * t, fromZ + dz * t)) return false;
            }
            return true;
        }

        private IEnumerable<(int Cell, float Step)> Neighbours(int cell)
        {
            int column = cell % _size, row = cell / _size;
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0 || !IsFreeCell(column + dc, row + dr)) continue;
                    bool diagonal = dr != 0 && dc != 0;
                    // Don't cut corners between two obstacles.
                    if (diagonal && (!IsFreeCell(column + dc, row) || !IsFreeCell(column, row + dr))) continue;
                    yield return ((row + dr) * _size + column + dc, diagonal ? Diagonal : 1f);
                }
            }
        }

        /// <summary>The cell here, or the closest free one within reach (in cells): bodies can press into a blocked margin.</summary>
        private int NearestFree(float x, float z, int reach = 2)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            int column = (int)MathF.Floor((x + _halfSize) / CellSize), row = (int)MathF.Floor((z + _halfSize) / CellSize);
            if (IsFreeCell(column, row)) return row * _size + column;
            for (int r = row - reach; r <= row + reach; r++)
            {
                for (int c = column - reach; c <= column + reach; c++)
                {
                    if (!IsFreeCell(c, r)) continue;
                    var (cx, cz) = Center(r * _size + c);
                    float distance = (cx - x) * (cx - x) + (cz - z) * (cz - z);
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    best = r * _size + c;
                }
            }
            return best;
        }

        private bool IsFreeCell(int column, int row) =>
            column >= 0 && row >= 0 && column < _size && row < _size && !_blocked[row * _size + column];

        private int CellAt(float x, float z)
        {
            int column = (int)MathF.Floor((x + _halfSize) / CellSize), row = (int)MathF.Floor((z + _halfSize) / CellSize);
            return column < 0 || row < 0 || column >= _size || row >= _size ? -1 : row * _size + column;
        }

        private (float X, float Z) Center(int cell) =>
            ((cell % _size + 0.5f) * CellSize - _halfSize, (cell / _size + 0.5f) * CellSize - _halfSize);
    }
}
