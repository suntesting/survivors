using Godot;

namespace Survivors
{
    /// <summary>The Soldier's model slowly turning, in a small 3D world of its own. Idle while hidden.</summary>
    public partial class RigTurntable : SubViewportContainer
    {
        private SubViewport _viewport;
        private Node3D _rig;

        public override void _Ready()
        {
            Stretch = true;
            MouseFilter = MouseFilterEnum.Ignore;
            _viewport = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa2X };
            AddChild(_viewport);

            _viewport.AddChild(new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    AmbientLightSource = Godot.Environment.AmbientSource.Color,
                    AmbientLightColor = new Color("b9a8e0"),
                    AmbientLightEnergy = 0.7f
                }
            });
            _viewport.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35f, 30f, 0), LightEnergy = 1.2f });
            _viewport.AddChild(new Camera3D { Position = new Vector3(0, 1.12f, 2.45f), RotationDegrees = new Vector3(-6f, 0, 0), Fov = 40f });
            _rig = new SurvivorRig { RotationDegrees = new Vector3(0, 150f, 0) };
            _viewport.AddChild(_rig);
        }

        public override void _Process(double delta)
        {
            bool shown = IsVisibleInTree();
            _viewport.RenderTargetUpdateMode = shown ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
            _viewport.ProcessMode = shown ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
            if (shown) _rig.RotateY((float)delta * 0.7f);
        }
    }
}
