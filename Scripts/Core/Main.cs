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
    /// starts the round. When the round ends, the arena is torn down and the
    /// skill tree screen is shown again -- so the between-rounds loop is just
    /// "show skill tree -> start run -> round ends -> show skill tree" forever.
    ///
    /// _skillTreeUI / _hud / _upgradeUI persist for the whole session as direct
    /// children of Main; _arenaRoot (player, spawner, enemies, projectiles,
    /// ground, lighting) is created and QueueFree()'d fresh each run.
    /// </summary>
    public partial class Main : Node3D
    {
        private const float ArenaHalfSize = 24f;

        private SkillTreeUI _skillTreeUI;
        private HUD _hud;
        private UpgradeChoiceUI _upgradeUI;

        private Node3D _arenaRoot;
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

            RoundManager.Instance.RoundEnded += OnRoundEnded;

            _skillTreeUI.Open(StartRun);
        }

        private void StartRun()
        {
            _hud.Visible = true;

            _arenaRoot = new Node3D();
            AddChild(_arenaRoot);

            BuildLighting(_arenaRoot);
            BuildGround(_arenaRoot);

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
            // TODO (post-alpha): a proper win/lose screen before returning to the skill tree (GDD section 9).

            _hud.Visible = false;

            _arenaRoot?.QueueFree();
            _arenaRoot = null;
            _player = null;
            _spawner = null;

            _skillTreeUI.Open(StartRun);
        }

        private void BuildGround(Node3D parent)
        {
            var ground = new StaticBody3D();
            parent.AddChild(ground);
            ground.SetCollisionLayerValue(1, true);

            var collision = new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(ArenaHalfSize * 2f, 1f, ArenaHalfSize * 2f) },
                Position = new Vector3(0, -0.5f, 0)
            };
            ground.AddChild(collision);

            var mesh = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(ArenaHalfSize * 2f, ArenaHalfSize * 2f) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.28f, 0.22f) }
            };
            ground.AddChild(mesh);
        }

        private void BuildLighting(Node3D parent)
        {
            var light = new DirectionalLight3D
            {
                Rotation = new Vector3(Mathf.DegToRad(-55f), Mathf.DegToRad(-30f), 0)
            };
            parent.AddChild(light);
        }
    }
}
