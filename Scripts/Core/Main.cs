using Godot;

namespace Survivors
{
    /// <summary>
    /// Alpha entry point. Attached to Main.tscn (a single empty Node3D root --
    /// the ONLY hand-authored scene file in the project; everything else is
    /// built here in code so there's no hand-written .tscn syntax to get wrong
    /// without the editor available to verify it -- see PlayerController.cs for
    /// more on why).
    ///
    /// Flow (GDD section 7 meta-progression loop): on launch, show the skill
    /// tree screen first so any banked points from a previous session can be
    /// spent before playing. "Start Run" builds a fresh arena (_arenaRoot) and
    /// starts the round. When the round ends, the arena is torn down and a summary
    /// is shown, which leads back to the skill tree screen -- so the loop is just
    /// "skill tree -> start run -> round ends -> summary -> skill tree" forever.
    ///
    /// _skillTreeUI / _hud / _upgradeUI / _summaryUI persist for the whole session as direct
    /// children of Main; _arenaRoot (player, spawner, enemies, projectiles,
    /// ground, lighting) is created and QueueFree()'d fresh each run.
    /// </summary>
    public partial class Main : Node3D
    {
        private SkillTreeUI _skillTreeUI;
        private HUD _hud;
        private UpgradeChoiceUI _upgradeUI;
        private RoundSummaryUI _summaryUI;

        private Node3D _arenaRoot;
        private Node3D _warmUpStage;
        private PlayerController _player;
        private EnemySpawner _spawner;

        public override void _Ready()
        {
            _skillTreeUI = new SkillTreeUI();
            AddChild(_skillTreeUI);

            _hud = new HUD();
            AddChild(_hud);
            _hud.Visible = false;

            _upgradeUI = new UpgradeChoiceUI();
            AddChild(_upgradeUI);

            _summaryUI = new RoundSummaryUI();
            AddChild(_summaryUI);

            RoundManager.Instance.RoundEnded += OnRoundEnded;

            _skillTreeUI.Open(StartRun);
            WarmUpGraphics();
        }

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

            Arena.AddLighting(_arenaRoot);
            Scenery.Build(_arenaRoot);
            BuildCollision(_arenaRoot);

            _player = new PlayerController();
            _arenaRoot.AddChild(_player);
            _player.Position = Vector3.Zero;

            // GDD section 7: apply this account's banked skill-tree ranks onto the
            // fresh PlayerStats before anything else touches it, so the 30-second
            // in-round upgrade picks stack on top of the persistent bonuses.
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
            GetTree().Paused = false; // defensive: don't let a mistimed pause carry into the skill tree screen
            UpgradeManager.Instance.StopForRoundEnd();
            GD.Print(won ? "[Main] Round WON -- timer reached the end." : "[Main] Round LOST -- party wiped.");

            _hud.Visible = false;
            Sfx.Play(won ? SoundId.RoundWon : SoundId.RoundLost);

            _arenaRoot?.QueueFree();
            _arenaRoot = null;
            _player = null;
            _spawner = null;

            // RoundManager has already banked the XP by now.
            _summaryUI.Open(won, RoundManager.Instance, XPManager.Instance.SharedRoundXP,
                SaveManager.Instance.AvailableSkillPoints, () => _skillTreeUI.Open(StartRun));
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
