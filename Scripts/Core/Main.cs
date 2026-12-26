using Godot;

namespace Survivors
{
    /// <summary>
    /// Entry point, attached to Main.tscn (an empty root; everything else is built
    /// in code). Title -> character select -> stage select -> round -> summary ->
    /// skill tree -> stage select, and so on. The screens last for the whole session;
    /// _arenaRoot holds one round and is thrown away afterwards.
    /// </summary>
    public partial class Main : Node3D
    {
        private readonly TitleScreen _title = new();
        private readonly SettingsScreen _settings = new();
        private readonly CharacterSelectScreen _characters = new();
        private readonly StageSelectScreen _stages = new();
        private readonly SkillTreeScreen _skillTree = new();
        private readonly HUD _hud = new();
        private readonly UpgradeChoiceUI _upgradeUI = new();
        private readonly RoundSummaryUI _summaryUI = new();
        private readonly PauseMenu _pause = new();

        private Node3D _arenaRoot;
        private Node3D _warmUpStage;
        private PlayerController _player;
        private EnemySpawner _spawner;

        public override void _Ready()
        {
            foreach (var screen in new CanvasLayer[] { _hud, _title, _settings, _characters, _stages, _skillTree, _upgradeUI, _summaryUI, _pause })
            {
                AddChild(screen);
            }
            _hud.Visible = false;
            _pause.Settings = _settings;
            RoundManager.Instance.RoundEnded += OnRoundEnded;

            ShowTitle();
            WarmUpGraphics();
        }

        private void ShowTitle() => _title.Open(ShowCharacters, () => _settings.Open(ShowTitle));

        private void ShowCharacters() => _characters.Open(ShowStages, () => _skillTree.Open(ShowCharacters), ShowTitle);

        private void ShowStages() => _stages.Open(StartRun, ShowCharacters);
        /// <summary>Prepares the arena's graphics behind the start screen, so the first fight doesn't stutter.</summary>
        private void WarmUpGraphics()
        {
            _warmUpStage = new Node3D();
            AddChild(_warmUpStage);
            Arena.AddLighting(_warmUpStage);
            var camera = new Camera3D { Position = new Vector3(0, 30f, 0), RotationDegrees = new Vector3(-60f, 0, 0) };
            _warmUpStage.AddChild(camera);
            Effects.WarmUp(camera);
        }

        private void StartRun()
        {
            _warmUpStage?.QueueFree();
            _warmUpStage = null;
            _hud.Visible = true;

            _arenaRoot = new Node3D();
            AddChild(_arenaRoot);

            StageId stage = GameModeConfig.Instance.CurrentStage;
            Arena.AddLighting(_arenaRoot, stage);
            Scenery.Build(_arenaRoot, stage);
            BuildCollision(_arenaRoot);

            _player = new PlayerController();
            _arenaRoot.AddChild(_player);
            _player.Position = Vector3.Zero;

            // Before anything else touches the stats, so the round's upgrades stack on top.
            SkillTreeEffects.ApplyPersistentBonuses(_player.Stats, SaveManager.Instance);

            _player.Stats.HealthChanged += _hud.SetHealth;
            // Show this run's starting health; the signal only fires on later changes.
            _hud.SetHealth(_player.Stats.CurrentHealth, _player.Stats.MaxHealth);

            _hud.ShowAbilities(_player.Abilities);

            _spawner = new EnemySpawner { Target = _player };
            _arenaRoot.AddChild(_spawner);

            UpgradeManager.Instance.BeginForPlayer(_player.Stats, _upgradeUI);
            RoundManager.Instance.StartRound();
        }

        private void OnRoundEnded(bool won)
        {
            GetTree().Paused = false; // defensive: don't let a mistimed pause carry into the menus
            UpgradeManager.Instance.StopForRoundEnd();
            GD.Print(won ? "[Main] Round WON -- timer reached the end." : "[Main] Round LOST -- party wiped.");

            _hud.Visible = false;
            Sfx.Play(won ? SoundId.RoundWon : SoundId.RoundLost);

            _arenaRoot?.QueueFree();
            _arenaRoot = null;
            _player = null;
            _spawner = null;

            // RoundManager has already banked the win by now.
            _summaryUI.Open(won, RoundManager.Instance, XPManager.Instance,
                SaveManager.Instance.AvailableSkillPoints, () => _skillTree.Open(ShowStages));
        }

        private static void BuildCollision(Node3D parent)
        {
            const float half = ArenaLayout.HalfSize, wall = 1f, wallHeight = 4f;
            var world = new StaticBody3D();
            world.SetCollisionLayerValue(1, true);
            parent.AddChild(world);

            void AddBox(float x, float y, float z, float width, float height, float depth) =>
                world.AddChild(new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(width, height, depth) },
                    Position = new Vector3(x, y, z)
                });

            AddBox(0, -0.5f, 0, (half + wall) * 2f, 1f, (half + wall) * 2f);
            foreach (int side in new[] { -1, 1 })
            {
                AddBox((half + wall / 2f) * side, wallHeight / 2f, 0, wall, wallHeight, (half + wall) * 2f);
                AddBox(0, wallHeight / 2f, (half + wall / 2f) * side, (half + wall) * 2f, wallHeight, wall);
            }
            foreach (var prop in ArenaLayout.Props)
            {
                AddBox(prop.X, prop.Height / 2f, prop.Z, prop.SizeX, prop.Height, prop.SizeZ);
            }
        }
    }
}
