using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Money dropped by an enemy. It pops out, lands, and spins where it is until the
    /// player comes within PickupRange; then it flies to them and pays XP. A CoinField
    /// per arena moves all of them, so hundreds stay cheap: no physics bodies, and
    /// every piece shares one of three meshes.
    /// </summary>
    public partial class Coin : Node3D
    {
        private const int BigValue = 20, BarValue = 30;
        private const int GroundLimit = 200;

        /// <summary>What picking this up pays.</summary>
        public int Value { get; private set; }

        private enum State { Popping, Resting, Flying }
        private enum Look { Coin, Bar, Cash }

        private static readonly ArrayMesh[] Meshes = new ArrayMesh[3];
        private static CoinField _field;

        private State _state;
        private Look _look;
        private MeshInstance3D _model;
        private Vector3 _from, _to;
        private float _time, _spin, _speed;

        /// <summary>Drops this much value at a point. Must be called while both are in the scene.</summary>
        public static void Drop(Node3D arena, Vector3 position, int value)
        {
            if (value <= 0) return;
            if (!IsInstanceValid(_field) || _field.GetParent() != arena)
            {
                _field = new CoinField();
                arena.AddChild(_field);
            }
            _field.Scatter(position, value);
        }

        private float RestHeight => _look == Look.Coin ? 0.32f : 0.2f;

        private void Dress(Look look)
        {
            _look = look;
            _model.Mesh = Meshes[(int)look] ??= BuildMesh(look);
            // Coins lean back to face the camera; bars and cash lie flat.
            _model.Rotation = new Vector3(look == Look.Coin ? -0.45f : 0f, 0f, 0f);
        }

        private void Grow()
        {
            float most = _look == Look.Coin ? 40f : 120f;
            Scale = Vector3.One * (1f + 0.5f * Mathf.Min(1f, Value / most));
        }

        private static ArrayMesh BuildMesh(Look look)
        {
            var blocks = new List<LowPoly.Block>();
            void Box(float x, float y, float z, float width, float height, float depth, Color color, float glow, float taper = 1f) =>
                blocks.Add(new(new Vector3(x, y, z), new Vector2(width, depth), new Vector2(width * taper, depth * taper), height, color, glow));

            Color gold = new("ffc21f"), shine = new("fff3a8"), green = new("3fbf5a"), pale = new("c9f7b8"), band = new("fff6e6");
            switch (look)
            {
                case Look.Coin: // three crossed slabs make a round face
                    Box(0, 0, 0, 0.44f, 0.22f, 0.08f, gold, 0.22f);
                    Box(0, 0, 0, 0.36f, 0.36f, 0.09f, gold, 0.22f);
                    Box(0, 0, 0, 0.22f, 0.44f, 0.07f, gold, 0.22f);
                    Box(0, 0, 0, 0.09f, 0.24f, 0.13f, shine, 0.4f);
                    break;
                case Look.Bar:
                    Box(0, 0, 0, 0.86f, 0.26f, 0.46f, gold, 0.22f, 0.74f);
                    Box(0, 0.14f, 0, 0.46f, 0.03f, 0.18f, shine, 0.4f);
                    break;
                default: // a banded stack of notes
                    Box(0, -0.07f, 0, 0.8f, 0.11f, 0.46f, green, 0.18f);
                    Box(0.03f, 0.05f, -0.02f, 0.8f, 0.11f, 0.46f, green.Lightened(0.15f), 0.18f);
                    Box(0.03f, 0.11f, -0.02f, 0.6f, 0.02f, 0.3f, pale, 0.25f);
                    Box(0.02f, 0, -0.01f, 0.18f, 0.28f, 0.5f, band, 0.25f);
                    break;
            }
            return LowPoly.Merge(blocks);
        }

        /// <summary>Every coin in one arena.</summary>
        private sealed partial class CoinField : Node3D
        {
            private const float PopSeconds = 0.45f, PopHeight = 1.3f;
            private const float StreakSeconds = 0.4f, SparkleSeconds = 0.35f;
            private const int Sparkles = 6;

            private static FlowField _open;
            private static ArrayMesh _sparkleMesh;

            private readonly List<Coin> _coins = new();
            private readonly MeshInstance3D[] _sparkles = new MeshInstance3D[Sparkles];
            private readonly float[] _sparkleAge = new float[Sparkles];
            private PlayerController _player;
            private float _sinceLastPickup = 10f;
            private int _streak;

            public override void _Ready()
            {
                _open ??= ArenaLayout.BuildFlowField();
                _sparkleMesh ??= LowPoly.Merge(new List<LowPoly.Block>
                {
                    new(Vector3.Zero, new Vector2(0.4f, 0.04f), new Vector2(0.4f, 0.04f), 0.04f, Colors.White, 0.8f),
                    new(Vector3.Zero, new Vector2(0.045f, 0.045f), new Vector2(0.045f, 0.045f), 0.4f, Colors.White, 0.8f)
                });
                for (int i = 0; i < Sparkles; i++)
                {
                    _sparkles[i] = Instance(_sparkleMesh);
                    _sparkles[i].Visible = false;
                    AddChild(_sparkles[i]);
                    _sparkleAge[i] = -i * 0.2f;
                }
            }

            public void Scatter(Vector3 origin, int value)
            {
                int parts = value >= BigValue ? 4 : 1;
                if (_coins.Count + parts > GroundLimit && MergeIntoNearest(origin, value)) return;

                if (parts == 1)
                {
                    Add(origin, value, Look.Coin);
                    return;
                }
                int small = value / 6;
                for (int i = 1; i < parts; i++) Add(origin, small, Look.Coin);
                Add(origin, value - small * (parts - 1), GD.Randf() < 0.5f ? Look.Bar : Look.Cash);
            }

            private bool MergeIntoNearest(Vector3 origin, int value)
            {
                Coin nearest = null;
                float best = float.PositiveInfinity;
                foreach (var coin in _coins)
                {
                    if (coin._state == State.Flying) continue;
                    float distance = coin._to.DistanceSquaredTo(origin);
                    if (distance >= best) continue;
                    best = distance;
                    nearest = coin;
                }
                if (nearest == null) return false;

                nearest.Value += value;
                if (nearest._look == Look.Coin && nearest.Value >= BarValue) nearest.Dress(Look.Bar);
                nearest.Grow();
                return true;
            }

            private void Add(Vector3 origin, int value, Look look)
            {
                var coin = new Coin { Value = value, _model = Instance(null), _spin = GD.Randf() * Mathf.Tau };
                coin.AddChild(coin._model);
                coin.Dress(look);
                coin.Grow();
                coin._to = LandingSpot(origin) + Vector3.Up * coin.RestHeight;
                coin._from = new Vector3(origin.X, 0.9f, origin.Z);
                coin.Position = coin._from;
                AddChild(coin);
                _coins.Add(coin);
            }

            private static MeshInstance3D Instance(Mesh mesh) => new()
            {
                Mesh = mesh,
                MaterialOverride = LowPoly.BlockMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };

            // Somewhere close by that the player can walk to: never in a prop or past the wall.
            private static Vector3 LandingSpot(Vector3 origin)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = GD.Randf() * Mathf.Tau, reach = (float)GD.RandRange(0.35, 1.2);
                    float x = origin.X + Mathf.Cos(angle) * reach, z = origin.Z + Mathf.Sin(angle) * reach;
                    if (_open.IsFree(x, z)) return new Vector3(x, 0, z);
                }
                // Died somewhere tight: search outwards for open ground.
                for (float reach = 0.25f; reach < ArenaLayout.HalfSize * 2f; reach += 0.25f)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        float angle = i * Mathf.Tau / 16f;
                        float x = origin.X + Mathf.Cos(angle) * reach, z = origin.Z + Mathf.Sin(angle) * reach;
                        if (_open.IsFree(x, z)) return new Vector3(x, 0, z);
                    }
                }
                return Vector3.Zero;
            }

            public override void _Process(double delta)
            {
                float dt = (float)delta;
                _sinceLastPickup += dt;
                if (_player == null) _player = FindPlayer();

                bool collecting = IsInstanceValid(_player) && !_player.IsDead;
                Vector3 player = collecting ? _player.GlobalPosition : Vector3.Zero;
                float range = collecting ? _player.Stats.PickupRange : 0f;
                Vector3 chest = player + Vector3.Up * 0.8f;

                for (int i = _coins.Count - 1; i >= 0; i--)
                {
                    Coin coin = _coins[i];
                    switch (coin._state)
                    {
                        case State.Popping:
                            coin._time += dt;
                            float u = Mathf.Min(1f, coin._time / PopSeconds);
                            coin.Position = coin._from.Lerp(coin._to, u) + Vector3.Up * (PopHeight * 4f * u * (1f - u));
                            coin.Rotation = new Vector3(0, coin._spin + u * Mathf.Tau * 2f, 0);
                            if (u >= 1f) coin._state = State.Resting;
                            break;

                        case State.Resting:
                            coin._spin += dt * (coin._look == Look.Coin ? 3.5f : 1.2f);
                            coin.Rotation = new Vector3(0, coin._spin, 0);
                            float dx = coin._to.X - player.X, dz = coin._to.Z - player.Z;
                            if (collecting && dx * dx + dz * dz <= range * range)
                            {
                                coin._state = State.Flying;
                                coin._speed = 5f;
                            }
                            break;

                        case State.Flying:
                            if (!collecting) break;
                            coin._speed += 40f * dt;
                            coin.Position = coin.Position.MoveToward(chest, coin._speed * dt);
                            coin.Rotation = new Vector3(0, coin.Rotation.Y + dt * 14f, 0);
                            if (coin.Position.DistanceSquaredTo(chest) > 0.16f) break;
                            Pay(i);
                            if (GetTree().Paused) return; // that filled the bar
                            break;
                    }
                }
                Twinkle(dt);
            }

            private void Pay(int index)
            {
                Coin coin = _coins[index];
                _coins.RemoveAt(index); // gone before paying, so it can't pay twice
                coin.QueueFree();

                _streak = _sinceLastPickup < StreakSeconds ? Mathf.Min(_streak + 1, 14) : 0;
                _sinceLastPickup = 0f;
                Sfx.Play(SoundId.Coin, pitch: 1f + 0.05f * _streak);
                XPManager.Instance.Collect(coin.Value);
            }

            // A few glints that hop from coin to coin.
            private void Twinkle(float dt)
            {
                for (int i = 0; i < Sparkles; i++)
                {
                    _sparkleAge[i] += dt;
                    if (_sparkleAge[i] >= SparkleSeconds)
                    {
                        _sparkles[i].Visible = false;
                        // Rest a while between glints; more coins, less rest.
                        if (_coins.Count == 0 || _sparkleAge[i] < SparkleSeconds + Mathf.Max(0.05f, 1f - _coins.Count / 30f)) continue;
                        Coin coin = _coins[(int)(GD.Randi() % (uint)_coins.Count)];
                        if (coin._state != State.Resting) continue;
                        _sparkleAge[i] = 0f;
                        _sparkles[i].Position = coin.Position + new Vector3((float)GD.RandRange(-0.15, 0.15), 0.18f, 0.08f);
                        _sparkles[i].Visible = true;
                    }
                    if (_sparkles[i].Visible)
                    {
                        _sparkles[i].Scale = Vector3.One * Mathf.Max(0.01f, Mathf.Sin(Mathf.Pi * _sparkleAge[i] / SparkleSeconds));
                    }
                }
            }

            private PlayerController FindPlayer()
            {
                foreach (Node node in GetParent().GetChildren())
                {
                    if (node is PlayerController player) return player;
                }
                return null;
            }
        }
    }
}
