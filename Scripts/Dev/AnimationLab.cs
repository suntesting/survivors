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
        private EnemyRig _enemy;
        private StageId _stage = StageId.Zombies;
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
            AddChild(_survivor);
            ShowEnemy();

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
            Choice<StageId>(stage => { _stage = stage; ShowEnemy(); });
            Choice<EnemyKind>(kind => { _kind = kind; ShowEnemy(); });
            Button("Enemy: wind up", () => _enemy.PlayTell(0.8f));
            Button("Enemy: leap", () => _enemy.PlayLeap(0.5f));
            Button("Enemy: vanish", () => _enemy.PlayTell(0.8f, vanish: true));
            Button("Enemy: attack", () => _enemy.PlayAttack());
            Button("Enemy: hit", () =>
            {
                _enemy.PlayHit();
                Effects.EnemyHit(this, _enemy.GlobalPosition + Vector3.Up, EnemyFlavour.Blood(_stage, _kind));
            });
            Button("Enemy: death", () =>
            {
                _enemy.PlayDeath(false);
                var (cry, pitch) = EnemyFlavour.DeathCry(_stage, _kind);
                Effects.EnemyDeath(this, _enemy.GlobalPosition + Vector3.Up, EnemyFlavour.Blood(_stage, _kind), EnemyFlavour.Remains(_stage), cry, pitch);
            });
            Button("Stand up again", () => { _survivor.ResetPose(); _enemy.ResetPose(); });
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
            _enemy.Velocity = _moving ? -_enemy.GlobalBasis.Z.Normalized() * EnemyData.Of(_stage, _kind).MoveSpeed : Vector3.Zero;
            if (!_spinning) return;
            _survivor.RotateY((float)delta);
            _enemy.RotateY((float)delta);
        }

        private void ShowEnemy()
        {
            _enemy?.QueueFree();
            _enemy = EnemyRig.Create(_stage, _kind);
            _enemy.Position = new Vector3(0.9f, 0, 0);
            _enemy.RotationDegrees = new Vector3(0, 205, 0);
            AddChild(_enemy);
        }

        /// <summary>A drop-down list with every value of an enum.</summary>
        private void Choice<T>(Action<T> chosen) where T : struct, Enum
        {
            var list = new OptionButton { FocusMode = Control.FocusModeEnum.None };
            foreach (var value in Enum.GetValues<T>()) list.AddItem(value.ToString());
            list.ItemSelected += index => chosen(Enum.GetValues<T>()[index]);
            _buttons.AddChild(list);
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
