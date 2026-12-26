using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Survivors
{
    /// <summary>
    /// Autoload that plays sound effects from anywhere: Sfx.Play(SoundId.Shot, position).
    /// Leave out the position for menu sounds. Crowds make a lot of noise at once,
    /// so each sound limits how often it can start and how many can overlap.
    /// M mutes.
    /// </summary>
    public partial class Sfx : Node
    {
        private const int WorldVoices = 24, MenuVoices = 4;
        private const int MasterBus = 0;

        // Added to every rule below: raises or lowers the whole mix.
        private const float MixDecibels = 5f;

        /// <summary>Volume, shortest gap between two of the same sound, and how many can overlap.</summary>
        private readonly record struct Rule(float Decibels, float Gap = 0.04f, int Overlap = 3);

        private static Rule RuleFor(SoundId id) => id switch
        {
            SoundId.Shot => new(-8f, 0.03f, 4),
            SoundId.TurretShot => new(-15f, 0.05f, 3),
            SoundId.BulletHit => new(-20f),
            SoundId.EnemyHit => new(-13f, 0.05f, 3),
            SoundId.EnemyDeath => new(-12f, 0.07f, 4),
            SoundId.Groan => new(-19f, 0.6f, 3),
            SoundId.Screech => new(-19f, 0.8f, 2),
            SoundId.Roar => new(-13f, 1.2f, 2),
            SoundId.HeavyStep => new(-13f, 0.12f, 3),
            SoundId.Slam => new(-6f, 0.1f, 2),
            SoundId.PlayerHurt => new(-9f, 0.25f, 1),
            SoundId.PlayerDeath => new(-6f, 0.5f, 1),
            SoundId.Dodge => new(-12f),
            SoundId.Deploy => new(-10f),
            SoundId.SpikeStab => new(-15f, 0.1f, 2),
            SoundId.Shockwave => new(-5f, 0.1f, 2),
            SoundId.Click => new(-16f),
            // Quiet, and never many at once: a big sweep should ripple, not roar.
            SoundId.Coin => new(-19f, 0.06f, 2),
            SoundId.LevelUp => new(-10f, 0.5f, 1),
            SoundId.Crowd => new(-13f, 2.5f, 1),
            SoundId.Howl => new(-19f, 1.5f, 2),
            SoundId.Beep or SoundId.Warble => new(-24f, 0.6f, 2),
            SoundId.Squelch => new(-17f, 0.15f, 3),
            SoundId.Zap => new(-14f, 0.08f, 3),
            SoundId.Blink => new(-13f, 0.1f, 2),
            SoundId.Scrap => new(-13f, 0.07f, 4),
            _ => new(-11f)
        };

        private static Sfx _instance;

        /// <summary>False for the first moment after launch, while the sounds are being made.</summary>
        public bool IsReady { get; private set; }

        private Task<byte[][]> _rendering;

        private readonly AudioStreamWav[,] _streams = new AudioStreamWav[Enum.GetValues<SoundId>().Length, SoundSynth.Variants];
        private readonly List<Voice> _world = new(), _menu = new();
        private readonly double[] _lastStart = new double[Enum.GetValues<SoundId>().Length];
        private readonly int[] _timesPlayed = new int[Enum.GetValues<SoundId>().Length];

        private sealed class Voice
        {
            public Node Player;
            public SoundId Id;
            public double Started = double.NegativeInfinity;
            public bool Busy => Player is AudioStreamPlayer3D world ? world.Playing : ((AudioStreamPlayer)Player).Playing;
        }

        /// <summary>0 to 1. Kept between sessions once saved.</summary>
        public static float Volume
        {
            get => Mathf.DbToLinear(AudioServer.GetBusVolumeDb(MasterBus));
            set => AudioServer.SetBusVolumeDb(MasterBus, Mathf.LinearToDb(Mathf.Clamp(value, 0.0001f, 1f)));
        }

        public override void _EnterTree() => _instance = this;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // menus make sounds while the game is paused
            Array.Fill(_lastStart, double.NegativeInfinity);
            // Catches the peaks when a lot happens at once, instead of distorting.
            AudioServer.AddBusEffect(MasterBus, new AudioEffectHardLimiter { CeilingDb = -1f });

            _rendering = Task.Run(RenderAll); // takes most of a second, so don't hold up the start screen
            for (int i = 0; i < WorldVoices; i++)
            {
                // Full volume at the player's distance from the camera, and quieter beyond.
                var player = new AudioStreamPlayer3D { UnitSize = 13f, MaxDb = 0f, AttenuationFilterCutoffHz = 20500f };
                AddChild(player);
                _world.Add(new Voice { Player = player });
            }
            for (int i = 0; i < MenuVoices; i++)
            {
                var player = new AudioStreamPlayer();
                AddChild(player);
                _menu.Add(new Voice { Player = player });
            }
            LoadSettings();
        }

        public override void _Process(double delta)
        {
            if (!_rendering.IsCompleted) return;
            byte[][] sounds = _rendering.Result;
            for (int i = 0; i < sounds.Length; i++)
            {
                _streams[i / SoundSynth.Variants, i % SoundSynth.Variants] = new AudioStreamWav
                {
                    Format = AudioStreamWav.FormatEnum.Format16Bits,
                    MixRate = SoundSynth.SampleRate,
                    Data = sounds[i]
                };
            }
            IsReady = true;
            SetProcess(false);
        }

        public override void _ExitTree()
        {
            foreach (var voice in _world) ((AudioStreamPlayer3D)voice.Player).Stop();
            foreach (var voice in _menu) ((AudioStreamPlayer)voice.Player).Stop();
            OS.DelayMsec(60); // let the audio thread let go of them, or Godot reports a leak
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.M }) return;
            AudioServer.SetBusMute(MasterBus, !AudioServer.IsBusMute(MasterBus));
            SaveSettings();
        }

        public static void Play(SoundId id, Vector3? at = null, float pitch = 1f) => _instance?.Start(id, at, pitch);

        /// <summary>For the automated gameplay test.</summary>
        public int TimesPlayed(string name) => _timesPlayed[(int)Enum.Parse<SoundId>(name)];

        private void Start(SoundId id, Vector3? at, float pitch)
        {
            if (!IsReady) return;
            var rule = RuleFor(id);
            double now = Time.GetTicksMsec() / 1000.0;
            if (now - _lastStart[(int)id] < rule.Gap) return;

            var voices = at.HasValue ? _world : _menu;
            Voice free = null, oldest = voices[0];
            int same = 0;
            foreach (var voice in voices)
            {
                if (!voice.Busy) free ??= voice;
                else if (voice.Id == id) same++;
                if (voice.Started < oldest.Started) oldest = voice;
            }
            if (same >= rule.Overlap) return;

            var chosen = free ?? oldest;
            chosen.Id = id;
            chosen.Started = _lastStart[(int)id] = now;
            _timesPlayed[(int)id]++;

            var stream = _streams[(int)id, GD.Randi() % SoundSynth.Variants];
            if (chosen.Player is AudioStreamPlayer3D world)
            {
                world.Stream = stream;
                world.VolumeDb = rule.Decibels + MixDecibels;
                world.PitchScale = pitch * (float)GD.RandRange(0.94, 1.06);
                world.GlobalPosition = at.Value;
                world.Play();
            }
            else if (chosen.Player is AudioStreamPlayer menu)
            {
                menu.Stream = stream;
                menu.VolumeDb = rule.Decibels + MixDecibels;
                menu.PitchScale = pitch;
                menu.Play();
            }
        }

        // 16-bit samples for each sound and variant, in order.
        private static byte[][] RenderAll()
        {
            var sounds = new byte[Enum.GetValues<SoundId>().Length * SoundSynth.Variants][];
            for (int i = 0; i < sounds.Length; i++)
            {
                float[] samples = SoundSynth.Render((SoundId)(i / SoundSynth.Variants), i % SoundSynth.Variants);
                sounds[i] = new byte[samples.Length * 2];
                for (int s = 0; s < samples.Length; s++)
                {
                    BitConverter.TryWriteBytes(sounds[i].AsSpan(s * 2), (short)(samples[s] * short.MaxValue));
                }
            }
            return sounds;
        }

        // GameSettings shares the file, so it does the reading and writing.
        private static void LoadSettings()
        {
            var file = GameSettings.Read();
            if (file == null) return;
            Volume = (float)file.GetValue("sound", "volume", 1f);
            AudioServer.SetBusMute(MasterBus, (bool)file.GetValue("sound", "muted", false));
        }

        /// <summary>Tests, which use their own save file, leave the player's settings alone.</summary>
        public static void SaveSettings() => GameSettings.Write(file =>
        {
            file.SetValue("sound", "volume", Volume);
            file.SetValue("sound", "muted", AudioServer.IsBusMute(MasterBus));
        });
    }
}
