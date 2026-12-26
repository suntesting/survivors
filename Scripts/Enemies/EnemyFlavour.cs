using Godot;

namespace Survivors
{
    /// <summary>The voice, blood and warning colour of each stage's enemies.</summary>
    public static class EnemyFlavour
    {
        /// <summary>For wind-ups, landing spots and shots. Bright, and unlike the player's yellow bullets.</summary>
        public static Color Warning(StageId stage) => stage switch
        {
            StageId.Nightfall => new Color("ff3054"),
            StageId.Robots => new Color("4fe8ff"),
            StageId.Fantasy => new Color("ff2a78"),
            StageId.Aliens => new Color("ff4ae0"),
            StageId.Cosmic => new Color("ff6a2a"),
            _ => new Color("ff6a3a")
        };

        /// <summary>What flies out when they're hit.</summary>
        public static Color Blood(StageId stage, EnemyKind kind) => (stage, kind) switch
        {
            (StageId.Nightfall, EnemyKind.Runner) => new Color("b3202e"),
            (StageId.Nightfall, _) => new Color("7a3fae"),
            (StageId.Robots, _) => new Color("ffc23a"),
            (StageId.Fantasy, EnemyKind.Walker) => new Color("5fe06a"),
            (StageId.Fantasy, EnemyKind.Runner) => new Color("f0dcae"),
            (StageId.Fantasy, _) => new Color("6fae3a"),
            (StageId.Aliens, EnemyKind.Walker) => new Color("7dff4a"),
            (StageId.Aliens, _) => new Color("7fe8ff"),
            (StageId.Cosmic, EnemyKind.Runner) => new Color("f8ff5a"),
            (StageId.Cosmic, _) => new Color("9a4fd0"),
            _ => new Color("6f9c3a")
        };

        /// <summary>What's left hanging in the air after a death, or null for nothing.</summary>
        public static Color? Remains(StageId stage) => stage switch
        {
            StageId.Nightfall => new Color("2a1836"), // bats and smoke
            StageId.Robots => new Color("5a5f66"), // nuts and bolts
            StageId.Aliens => new Color("3fbf5a"),
            StageId.Cosmic => new Color("2a1c4a"), // ink
            _ => null
        };

        public static (SoundId Sound, float Pitch) Voice(StageId stage, EnemyKind kind) => (stage, kind) switch
        {
            (StageId.Nightfall, EnemyKind.Walker) => (SoundId.Groan, 1.35f),
            (StageId.Nightfall, EnemyKind.Runner) => (SoundId.Howl, 1f),
            (StageId.Nightfall, _) => (SoundId.Roar, 1.25f),
            (StageId.Robots, EnemyKind.Walker) => (SoundId.Beep, 1f),
            (StageId.Robots, EnemyKind.Runner) => (SoundId.Beep, 1.5f),
            (StageId.Robots, _) => (SoundId.Beep, 0.5f),
            (StageId.Fantasy, EnemyKind.Walker) => (SoundId.Squelch, 1f),
            (StageId.Fantasy, EnemyKind.Runner) => (SoundId.Screech, 1.4f),
            (StageId.Fantasy, _) => (SoundId.Roar, 0.9f),
            (StageId.Aliens, EnemyKind.Walker) => (SoundId.Warble, 1.3f),
            (StageId.Aliens, EnemyKind.Runner) => (SoundId.Warble, 1.7f),
            (StageId.Aliens, _) => (SoundId.Warble, 0.55f),
            (StageId.Cosmic, EnemyKind.Walker) => (SoundId.Squelch, 0.75f),
            (StageId.Cosmic, EnemyKind.Runner) => (SoundId.Screech, 0.7f),
            (StageId.Cosmic, _) => (SoundId.Roar, 0.65f),
            (_, EnemyKind.Runner) => (SoundId.Screech, 1f),
            (_, EnemyKind.Brute) => (SoundId.Roar, 1f),
            _ => (SoundId.Groan, 1f)
        };

        public static (SoundId Sound, float Pitch) DeathCry(StageId stage, EnemyKind kind)
        {
            float pitch = kind switch
            {
                EnemyKind.Runner => 1.35f,
                EnemyKind.Brute => 0.65f,
                _ => 1f
            };
            return stage switch
            {
                StageId.Robots => (SoundId.Scrap, pitch),
                StageId.Fantasy when kind == EnemyKind.Walker => (SoundId.Squelch, 1.2f),
                StageId.Aliens when kind != EnemyKind.Walker => (SoundId.Scrap, pitch * 1.2f),
                _ => (SoundId.EnemyDeath, pitch)
            };
        }
    }
}
