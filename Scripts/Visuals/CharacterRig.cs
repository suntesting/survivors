using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// A jointed low-poly character, animated in code: a humanoid, unless
    /// <see cref="HasLimbs"/> is off, which leaves only the torso and head. Gameplay sets
    /// <see cref="Velocity"/> and calls the Play... methods; it never touches the
    /// joints, so a modelled and rigged character can replace this later behind
    /// the same methods. Faces -Z, with its feet at the origin.
    /// </summary>
    public abstract partial class CharacterRig : Node3D
    {
        protected const float HipHeight = 0.80f;
        private const float RollHeight = 0.75f;
        private const float RollSeconds = 0.32f;
        private const float FlashSeconds = 0.09f;
        private const float FallSeconds = 0.45f;
        private const float SinkStartSeconds = 1.0f;
        private const float CorpseSeconds = 1.8f;

        private static readonly StandardMaterial3D FlashMaterial = new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 1f, 1f, 0.75f)
        };

        /// <summary>World-space velocity; drives the walk cycle.</summary>
        public Vector3 Velocity;

        protected Node3D Torso, Head;
        protected Node3D UpperArmL, UpperArmR, ForearmL, ForearmR;
        protected Node3D ThighL, ThighR, ShinL, ShinR;
        protected float Phase, Stride, Clock;
        protected bool IsDying => _deathTime >= 0f;

        /// <summary>Minimum time between pose updates; crowds can animate at a lower rate to save CPU.</summary>
        protected float UpdateInterval = 0f;

        /// <summary>How quickly the legs cycle for the distance covered.</summary>
        protected float StepsPerMetre = 2.3f;

        /// <summary>Creatures that aren't people switch this off and add their own joints to the torso.</summary>
        protected virtual bool HasLimbs => true;

        protected virtual float ShadowSize => 1.3f;

        /// <summary>The joint everything hangs from: tips over at death.</summary>
        protected Node3D Whole => _fall;

        private readonly Dictionary<Node3D, List<LowPoly.Block>> _blocks = new();
        private readonly List<MeshInstance3D> _parts = new();
        private float _sinceUpdate;
        private Node3D _fall, _roll, _hips;
        private MeshInstance3D _shadow;
        private Vector3 _rollAxis = Vector3.Left;
        private float _rollTime = -1f, _flashTime, _stagger, _deathTime = -1f, _deathHeight;
        private bool _removeCorpse;

        protected abstract void Build();
        protected abstract void PoseUpperBody(float dt);

        public override void _Ready()
        {
            _shadow = LowPoly.BlobShadow(ShadowSize);
            AddChild(_shadow);
            _fall = Joint(this, Vector3.Zero);
            _roll = Joint(_fall, new Vector3(0, RollHeight, 0));
            _hips = Joint(_roll, new Vector3(0, HipHeight - RollHeight, 0));
            Torso = Joint(_hips, Vector3.Zero);
            Head = Joint(Torso, new Vector3(0, 0.52f, 0));
            if (HasLimbs)
            {
                UpperArmL = Joint(Torso, new Vector3(-0.27f, 0.42f, 0));
                UpperArmR = Joint(Torso, new Vector3(0.27f, 0.42f, 0));
                ForearmL = Joint(UpperArmL, new Vector3(0, -ArmLength, 0));
                ForearmR = Joint(UpperArmR, new Vector3(0, -ArmLength, 0));
                ThighL = Joint(_hips, new Vector3(-0.12f, 0, 0));
                ThighR = Joint(_hips, new Vector3(0.12f, 0, 0));
                ShinL = Joint(ThighL, new Vector3(0, -0.38f, 0));
                ShinR = Joint(ThighR, new Vector3(0, -0.38f, 0));
            }
            Build();

            // One mesh per joint keeps the node count low when there are many characters.
            foreach (var (joint, blocks) in _blocks)
            {
                var part = new MeshInstance3D
                {
                    Mesh = LowPoly.Merge(blocks),
                    MaterialOverride = LowPoly.BlockMaterial,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                };
                joint.AddChild(part);
                _parts.Add(part);
            }
            _blocks.Clear();
            _sinceUpdate = GD.Randf() * UpdateInterval; // spread a crowd's updates over different frames
        }

        protected const float ArmLength = 0.28f;

        public void PlayHit()
        {
            _flashTime = FlashSeconds;
            _stagger = 1f;
            SetFlash(true);
        }

        /// <summary>Tumble once in a world-space direction.</summary>
        public void PlayDodge(Vector3 direction)
        {
            Vector3 local = GlobalBasis.Inverse() * direction;
            local.Y = 0f;
            if (local.LengthSquared() < 0.0001f) local = Vector3.Forward;
            _rollAxis = Vector3.Up.Cross(local.Normalized()).Normalized();
            _rollTime = 0f;
        }

        /// <summary>Fall over. With removeCorpse, then sink into the ground and free this node.</summary>
        public void PlayDeath(bool removeCorpse)
        {
            if (IsDying) return;
            _deathTime = 0f;
            _removeCorpse = removeCorpse;
            Velocity = Vector3.Zero;
        }

        /// <summary>Back to standing, for the animation lab.</summary>
        public virtual void ResetPose()
        {
            _deathTime = -1f;
            _rollTime = -1f;
            _fall.Transform = Transform3D.Identity;
            _shadow.Visible = true;
        }

        public override void _Process(double delta)
        {
            _sinceUpdate += (float)delta;
            if (_sinceUpdate < UpdateInterval) return;
            float dt = _sinceUpdate;
            _sinceUpdate = 0f;

            Clock += dt;
            AnimateLegs(dt);
            PoseUpperBody(dt);
            AnimateRoll(dt);
            AnimateHit(dt);
            AnimateDeath(dt);
        }

        private void AnimateLegs(float dt)
        {
            Vector3 local = GlobalBasis.Inverse() * Velocity;
            float speed = new Vector2(local.X, local.Z).Length();
            Stride = Mathf.MoveToward(Stride, Mathf.Clamp(speed / 3f, 0f, 1f), dt * 6f);
            Phase += speed * StepsPerMetre * dt;
            if (!HasLimbs) return;

            float forward = speed > 0.05f ? -local.Z / speed : 0f;
            float side = speed > 0.05f ? local.X / speed : 0f;
            PoseLeg(ThighL, ShinL, Phase, forward, side);
            PoseLeg(ThighR, ShinR, Phase + Mathf.Pi, forward, side);
            _hips.Position = new Vector3(0, HipHeight - RollHeight + Mathf.Abs(Mathf.Cos(Phase)) * 0.05f * Stride, 0);
            _hips.Rotation = new Vector3(-0.10f * forward * Stride, 0, -0.08f * side * Stride);
        }

        private void PoseLeg(Node3D thigh, Node3D shin, float phase, float forward, float side)
        {
            float swing = Mathf.Sin(phase) * Stride;
            thigh.Rotation = new Vector3(swing * 0.8f * forward, 0, swing * 0.5f * side);
            shin.Rotation = new Vector3(-Mathf.Max(0f, Mathf.Cos(phase)) * 1.0f * Stride, 0, 0);
        }

        private void AnimateRoll(float dt)
        {
            if (_rollTime < 0f)
            {
                _roll.Transform = new Transform3D(Basis.Identity, new Vector3(0, RollHeight, 0));
                return;
            }
            _rollTime += dt;
            float t = Mathf.Min(_rollTime / RollSeconds, 1f);
            float tuck = Mathf.Sin(t * Mathf.Pi);
            _roll.Basis = new Basis(_rollAxis, Mathf.SmoothStep(0f, 1f, t) * Mathf.Tau).Scaled(Vector3.One * (1f - 0.2f * tuck));
            _roll.Position = new Vector3(0, RollHeight - 0.2f * tuck, 0);
            ThighL.Rotation = ThighR.Rotation = new Vector3(1.7f * tuck, 0, 0);
            ShinL.Rotation = ShinR.Rotation = new Vector3(-2.0f * tuck, 0, 0);
            if (t >= 1f) _rollTime = -1f;
        }

        private void AnimateHit(float dt)
        {
            if (_flashTime > 0f)
            {
                _flashTime -= dt;
                if (_flashTime <= 0f) SetFlash(false);
            }
            _stagger = Mathf.MoveToward(_stagger, 0f, dt * 5f);
            Torso.Rotation += new Vector3(0.35f * _stagger, 0, 0);
        }

        private void AnimateDeath(float dt)
        {
            if (!IsDying) return;
            if (_deathTime == 0f) _deathHeight = Whole.Position.Y;
            _deathTime += dt;
            float t = Mathf.Min(_deathTime / FallSeconds, 1f);
            PoseDeath(t);
            // Killed in mid-air: fall from there, unless the pose itself is higher.
            if (_deathHeight > 0f) Whole.Position = Whole.Position with { Y = Mathf.Max(Whole.Position.Y, _deathHeight * (1f - t * t)) };
            _shadow.Visible = t < 1f;

            if (!_removeCorpse || _deathTime < SinkStartSeconds) return;
            _fall.Position += Vector3.Down * (_deathTime - SinkStartSeconds) * 0.6f; // PoseDeath starts from the ground each time
            if (_deathTime >= CorpseSeconds) QueueFree();
        }

        /// <summary>The fall itself, over t from 0 to 1. Must set the position of <see cref="Whole"/>.</summary>
        protected virtual void PoseDeath(float t)
        {
            Whole.Rotation = new Vector3(Mathf.Pi / 2f * t * t, 0, 0); // accelerates like a real fall
            Whole.Position = new Vector3(0, 0.12f * t, 0);
            if (!HasLimbs) return;
            UpperArmL.Rotation = UpperArmL.Rotation.Lerp(new Vector3(0.3f, 0, -1.3f), t);
            UpperArmR.Rotation = UpperArmR.Rotation.Lerp(new Vector3(0.3f, 0, 1.1f), t);
        }

        private void SetFlash(bool on)
        {
            foreach (var part in _parts) part.MaterialOverlay = on ? FlashMaterial : null;
        }

        protected static Node3D Joint(Node3D parent, Vector3 position)
        {
            var joint = new Node3D { Position = position };
            parent.AddChild(joint);
            return joint;
        }

        protected void Part(Node3D joint, Vector3 position, Vector2 bottom, Vector2 top, float height, Color color, float glow = 0f,
            int sides = 4, Vector3 tilt = default)
        {
            if (!_blocks.TryGetValue(joint, out var blocks)) _blocks[joint] = blocks = new List<LowPoly.Block>();
            blocks.Add(new LowPoly.Block(position, bottom, top, height, color, glow, sides, tilt));
        }

        /// <summary>A round part, with diameters instead of widths. Tilted a quarter turn (x), it lies along the body.</summary>
        protected void Round(Node3D joint, Vector3 position, Vector2 bottom, Vector2 top, float height, Color color,
            float glow = 0f, Vector3 tilt = default, int sides = 8) =>
            Part(joint, position, bottom, top, height, color, glow, sides, tilt);

        /// <summary>Both legs, with boots, in the given colours.</summary>
        protected void BuildLegs(Color trousers, Color boots)
        {
            foreach (var (thigh, shin) in new[] { (ThighL, ShinL), (ThighR, ShinR) })
            {
                Part(thigh, new Vector3(0, -0.19f, 0), new Vector2(0.15f, 0.17f), new Vector2(0.20f, 0.22f), 0.40f, trousers);
                Part(shin, new Vector3(0, -0.17f, 0), new Vector2(0.12f, 0.14f), new Vector2(0.15f, 0.17f), 0.34f, trousers);
                Part(shin, new Vector3(0, -0.37f, -0.05f), new Vector2(0.16f, 0.30f), new Vector2(0.14f, 0.20f), 0.10f, boots);
            }
        }

        /// <summary>Both arms, sleeves above and bare or gloved forearms below.</summary>
        protected void BuildArms(Color sleeve, Color forearm, Color hand)
        {
            foreach (var (upper, lower) in new[] { (UpperArmL, ForearmL), (UpperArmR, ForearmR) })
            {
                Part(upper, new Vector3(0, -0.12f, 0), new Vector2(0.12f, 0.13f), new Vector2(0.17f, 0.19f), 0.32f, sleeve);
                Part(lower, new Vector3(0, -0.12f, 0), new Vector2(0.09f, 0.10f), new Vector2(0.12f, 0.12f), 0.26f, forearm);
                Part(lower, new Vector3(0, -0.28f, 0), new Vector2(0.09f, 0.10f), new Vector2(0.11f, 0.12f), 0.10f, hand);
            }
        }
    }
}
