using Godot;

namespace Survivors
{
    /// <summary>Upper-body animation for enemies on two legs with two arms. The numbers give each its own way of moving.</summary>
    public abstract partial class HumanoidRig : EnemyRig
    {
        /// <summary>How far it leans forward (negative).</summary>
        protected virtual float Hunch => -0.32f;

        /// <summary>Where the arms rest: 0 hangs down, 1.6 points forward, 2.7 is overhead.</summary>
        protected virtual float ArmReach => 1.6f;
        protected virtual float ArmSwing => 0f;

        /// <summary>Where the arms go while winding up for a special move.</summary>
        protected virtual float TellReach => 2.6f;

        private float _lopsided;

        protected override void Build()
        {
            _lopsided = (float)GD.RandRange(-0.25, 0.25);
            base.Build();
        }

        protected override void PoseBody(float dt)
        {
            float sway = Mathf.Sin(Clock * 1.7f);
            float reach = ArmReach, lunge = 0f;
            if (Attack > 0f)
            {
                // Wind the arms up over the first 35%, then slam them down.
                float windUp = Mathf.SmoothStep(0f, 0.35f, Attack);
                float slam = Mathf.SmoothStep(0.35f, 0.6f, Attack);
                float recover = Mathf.SmoothStep(0.7f, 1f, Attack);
                // From wherever the arms rest, up overhead, then down in front.
                float pose = Mathf.Lerp(Mathf.Lerp(ArmReach, 2.7f, windUp), 0.8f, slam);
                reach = Mathf.Lerp(pose, ArmReach, recover);
                lunge = (0.2f * windUp - 0.6f * slam) * (1f - recover);
            }
            reach = Mathf.Lerp(reach, TellReach, Mathf.Max(Tell, Air));

            Torso.Rotation = new Vector3(Hunch + lunge, _lopsided * 0.5f, 0.10f * Mathf.Sin(Phase) * Stride + 0.03f * sway);
            Head.Rotation = new Vector3(-Hunch * 0.88f, 0, _lopsided + 0.08f * sway);
            float swing = Mathf.Sin(Phase) * ArmSwing * Stride;
            UpperArmL.Rotation = new Vector3(reach + _lopsided + 0.08f * sway - swing, 0, 0.12f);
            UpperArmR.Rotation = new Vector3(reach - _lopsided - 0.08f * sway + swing, 0, -0.12f);
            ForearmL.Rotation = new Vector3(0.25f + 0.10f * sway, 0, 0);
            ForearmR.Rotation = new Vector3(0.25f - 0.10f * sway, 0, 0);
        }
    }
}
