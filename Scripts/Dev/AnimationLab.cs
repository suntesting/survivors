using Godot;
using System;

namespace Survivors
{
    /// <summary>
    /// Dev-only viewer for models, animations and effects. Not part of the game:
    ///   Godot... --path . res://AnimationLab.tscn
    /// </summary>
    public partial class AnimationLab : Node3D
    {
        private static readonly string[] UpgradeIds = { "move_speed", "max_health", "damage", "fire_rate", "dodge_cooldown", "heal" };

        private SurvivorRig _survivor;
        private ZombieRig _zombie;
        private EnemyKind _kind = EnemyKind.Walker;
        private Camera3D _camera;
        private GridContainer _buttons;
        private bool _moving, _gameView, _spinning;

        public override void _Ready()
        {
            Arena.AddLighting(this);
            Arena.AddGround(this, 12f);
            _camera = new Camera3D { Fov = 45f, HOffset = -1.1f }; // keeps the models clear of the buttons
            AddChild(_camera);
            UpdateCamera();

            _survivor = new SurvivorRig { Position = new Vector3(-0.9f, 0, 0), RotationDegrees = new Vector3(0, 155, 0) };
            _zombie = new ZombieRig { Position = new Vector3(0.9f, 0, 0), RotationDegrees = new Vector3(0, 205, 0) };
            AddChild(_survivor);
            AddChild(_zombie);

            var layer = new CanvasLayer();
            AddChild(layer);
            _buttons = new GridContainer { Columns = 2, Position = new Vector2(16, 16) };
            layer.AddChild(_buttons);

            Button("Walk on/off", () => _moving = !_moving);
            Button("Spin on/off", () => _spinning = !_spinning);
            Button("Close-up / game camera", () => { _gameView = !_gameView; UpdateCamera(); });
            Button("Survivor: shoot", () =>
            {
                _survivor.PlayShoot();
                Effects.MuzzleFlash(this, _survivor.MuzzlePosition);
                Sfx.Play(SoundId.Shot);
            });
            Button("Survivor: dodge", () =>
            {
                _survivor.PlayDodge(-_survivor.GlobalBasis.Z);
                Effects.Dodge(this, _survivor.GlobalPosition);
            });
            Button("Survivor: hit", () => _survivor.PlayHit());
            Button("Survivor: death", () => _survivor.PlayDeath(false));
            foreach (var kind in Enum.GetValues<EnemyKind>())
            {
                Button("Show " + kind.ToString().ToLower(), () => ShowEnemy(kind));
            }
            Button("Zombie: attack", () => _zombie.PlayAttack());
            Button("Zombie: hit", () =>
            {
                _zombie.PlayHit();
                Effects.EnemyHit(this, _zombie.GlobalPosition + Vector3.Up);
            });
            Button("Zombie: death", () =>
            {
                _zombie.PlayDeath(false);
                Effects.EnemyDeath(this, _zombie.GlobalPosition + Vector3.Up);
            });
            Button("Stand up again", () => { _survivor.ResetPose(); _zombie.ResetPose(); });
            Button("Skill: turret", () => AddChild(new Turret { Position = new Vector3(-0.2f, 0, 1.4f) }));
            Button("Skill: spike trap", () => AddChild(new SpikeTrap { Position = new Vector3(-0.2f, 0, 1.4f) }));
            Button("Skill: shockwave", () => Effects.Shockwave(this, _survivor.GlobalPosition, AbilityData.ShockwaveRadius));
            var sounds = new MenuButton { Text = "Play a sound...", Flat = false };
            foreach (var sound in Enum.GetValues<SoundId>()) sounds.GetPopup().AddItem(sound.ToString(), (int)sound);
            sounds.GetPopup().IdPressed += sound => Sfx.Play((SoundId)sound);
            _buttons.AddChild(sounds);
            foreach (string id in UpgradeIds)
            {
                Button("Upgrade: " + id, () => Effects.Upgrade(this, _survivor.GlobalPosition, id));
            }
        }

        public override void _Process(double delta)
        {
            _survivor.Velocity = _moving ? -_survivor.GlobalBasis.Z * 6f : Vector3.Zero;
            _zombie.Velocity = _moving ? -_zombie.GlobalBasis.Z.Normalized() * EnemyData.Of(StageId.Zombies, _kind).MoveSpeed : Vector3.Zero;
            if (!_spinning) return;
            _survivor.RotateY((float)delta);
            _zombie.RotateY((float)delta);
        }

        private void ShowEnemy(EnemyKind kind)
        {
            var next = ZombieRig.Create(StageId.Zombies, kind);
            next.Position = _zombie.Position;
            next.RotationDegrees = new Vector3(0, 205, 0);
            _zombie.QueueFree();
            _zombie = next;
            _kind = kind;
            AddChild(next);
        }

        private void UpdateCamera()
        {
            _camera.Position = _gameView ? new Vector3(0, 11f, 7f) : new Vector3(0, 2.4f, 4.2f);
            _camera.LookAt(new Vector3(0, _gameView ? 0f : 0.8f, 0), Vector3.Up);
        }

        private void Button(string text, Action pressed)
        {
            var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
            button.Pressed += pressed;
            _buttons.AddChild(button);
        }
    }
}
