using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>Hurts and slows every zombie standing on it, stabbing its spikes up at each tick.</summary>
    public partial class SpikeTrap : Deployable
    {
        private static readonly Color Plate = new("2c2f34"), Rim = new("e0822f"), Spike = new("c9d2da");

        private Node3D _spikes;
        private float _untilTick;
        private float _raised;

        protected override float LifetimeSeconds => AbilityData.TrapSeconds;

        protected override void Build()
        {
            const float width = AbilityData.TrapRadius * 1.7f, edge = width / 2f;
            Joint(this, Vector3.Zero,
                Block(0, 0.03f, 0, new(width, width), new(width - 0.1f, width - 0.1f), 0.06f, Plate),
                Block(0, 0.05f, edge, new(width, 0.12f), new(width, 0.08f), 0.1f, Rim),
                Block(0, 0.05f, -edge, new(width, 0.12f), new(width, 0.08f), 0.1f, Rim),
                Block(edge, 0.05f, 0, new(0.12f, width), new(0.08f, width), 0.1f, Rim),
                Block(-edge, 0.05f, 0, new(0.12f, width), new(0.08f, width), 0.1f, Rim));

            var spikes = new List<LowPoly.Block>();
            for (int row = -2; row <= 2; row++)
            {
                for (int column = -2; column <= 2; column++)
                {
                    float height = 0.5f + 0.12f * ((row + column) & 1);
                    spikes.Add(Block(column * 0.55f, height / 2f, row * 0.55f, new(0.14f, 0.14f), new(0.02f, 0.02f), height, Spike));
                }
            }
            _spikes = Joint(this, Vector3.Zero, spikes.ToArray());
            SetSpikes(0f);
        }

        protected override void Work(float dt)
        {
            _untilTick -= dt;
            _raised = Mathf.MoveToward(_raised, 0f, dt * 2.5f);
            SetSpikes(_raised);

            foreach (var enemy in EnemyBase.Within(this, GlobalPosition, AbilityData.TrapRadius))
            {
                enemy.Slow(AbilityData.TrapSpeedFactor, 0.4f);
                if (_untilTick > 0f) continue;
                enemy.TakeDamage(AbilityData.TrapDamage * Power);
                _raised = 1f;
                Sfx.Play(SoundId.SpikeStab, GlobalPosition);
            }
            if (_untilTick <= 0f) _untilTick = AbilityData.TrapTickSeconds;
        }

        // Resting spikes still poke out a little, so the trap reads as dangerous.
        private void SetSpikes(float raised) => _spikes.Scale = new Vector3(1f, 0.3f + 0.7f * raised, 1f);
    }
}
