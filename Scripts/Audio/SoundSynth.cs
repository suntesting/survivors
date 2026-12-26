using System;

namespace Survivors
{
    public enum SoundId
    {
        Shot, TurretShot, BulletHit, EnemyHit, EnemyDeath,
        Groan, Screech, Roar, HeavyStep, Slam,
        PlayerHurt, PlayerDeath, Dodge,
        Deploy, SpikeStab, Shockwave,
        UpgradeOffer, UpgradeTaken, Coin, LevelUp, Crowd, Click, RoundWon, RoundLost,
        Howl, Beep, Squelch, Warble, Zap, Blink, Scrap // the later stages' enemies
    }

    /// <summary>
    /// Makes every sound effect from scratch, so there are no audio files to ship
    /// or license. Each is layered from tones, filtered noise and a simple voice
    /// (a buzz shaped by mouth-like resonances). The same sound and variant always
    /// come out the same. No Godot dependency; checked by Tests/SoundSynthTests.cs.
    /// </summary>
    public static class SoundSynth
    {
        public const int SampleRate = 32000;
        public const int Variants = 3;
        public const float Peak = 0.9f;

        private const float FadeSeconds = 0.004f;

        /// <summary>Samples between -Peak and Peak. Variants are the same sound, slightly different each time.</summary>
        public static float[] Render(SoundId id, int variant)
        {
            var s = new Mix(LengthOf(id), (int)id * 97 + variant * 7919 + 1);
            Build(id, s);
            return s.Finish();
        }

        private static float LengthOf(SoundId id) => id switch
        {
            SoundId.Click => 0.06f,
            SoundId.Coin => 0.16f,
            SoundId.BulletHit => 0.12f,
            SoundId.TurretShot => 0.16f,
            SoundId.EnemyHit => 0.16f,
            SoundId.Shot or SoundId.SpikeStab or SoundId.PlayerHurt => 0.26f,
            SoundId.Dodge or SoundId.HeavyStep => 0.32f,
            SoundId.Deploy => 0.4f,
            SoundId.Slam or SoundId.UpgradeOffer => 0.6f,
            SoundId.Zap or SoundId.Blink or SoundId.Squelch or SoundId.Beep => 0.45f,
            SoundId.Scrap => 0.7f,
            SoundId.Warble => 0.9f,
            SoundId.Howl => 1.4f,
            SoundId.EnemyDeath or SoundId.Screech => 0.7f,
            SoundId.UpgradeTaken => 0.8f,
            SoundId.Shockwave => 0.95f,
            SoundId.PlayerDeath or SoundId.LevelUp => 1.1f,
            SoundId.Groan => 1.2f,
            SoundId.Crowd => 1.8f,
            SoundId.Roar or SoundId.RoundLost => 1.5f,
            _ => 1.6f
        };

        private static void Build(SoundId id, Mix s)
        {
            switch (id)
            {
                case SoundId.Shot: // crack, body, then a short tail
                    s.Noise(0f, 0.03f, 5200f, 2500f, 0.7f, t => 1.1f * Decay(t, 0.008f));
                    s.Noise(0f, 0.25f, 1500f, 350f, 0.8f, t => 0.9f * Decay(t, 0.045f));
                    s.Tone(0f, 0.14f, 190f, 60f, t => 0.9f * Decay(t, 0.035f));
                    break;
                case SoundId.TurretShot: // tighter and more mechanical than the rifle
                    s.Noise(0f, 0.12f, 3200f, 1200f, 1.5f, t => Decay(t, 0.018f));
                    s.Tone(0f, 0.1f, 420f, 130f, t => 0.6f * Decay(t, 0.02f));
                    s.Tone(0.045f, 0.06f, 1900f, 1700f, t => 0.12f * Decay(t, 0.012f));
                    break;
                case SoundId.BulletHit:
                    s.Noise(0f, 0.1f, 3800f, 1800f, 2f, t => Decay(t, 0.015f));
                    s.Tone(0f, 0.08f, 900f * s.Vary(0.2f), 500f, t => 0.35f * Decay(t, 0.014f));
                    break;
                case SoundId.EnemyHit: // wet thump
                    s.Noise(0f, 0.15f, 1100f, 350f, 1.2f, t => Decay(t, 0.03f));
                    s.Tone(0f, 0.12f, 170f, 80f, t => 0.8f * Decay(t, 0.03f));
                    break;
                case SoundId.EnemyDeath: // last gasp, then the body lands
                    s.Voice(0f, 0.45f, 130f * s.Vary(0.15f), 60f, (620f, 380f), (1000f, 760f), 0.5f, u => 0.8f * Swell(u));
                    s.Noise(0.36f, 0.3f, 500f, 140f, 0.8f, t => 0.8f * Decay(t, 0.05f));
                    s.Tone(0.36f, 0.25f, 110f, 48f, t => 0.8f * Decay(t, 0.06f));
                    break;
                case SoundId.Groan:
                    s.Voice(0f, 1.15f, 88f * s.Vary(0.2f), 68f, (430f * s.Vary(0.2f), 560f), (820f, 980f), 0.35f, Swell);
                    break;
                case SoundId.Screech:
                    s.Voice(0f, 0.65f, 330f * s.Vary(0.15f), 520f, (900f, 1250f), (1900f, 2500f), 0.7f, Swell);
                    break;
                case SoundId.Roar:
                    s.Voice(0f, 1.4f, 58f * s.Vary(0.12f), 42f, (300f, 420f), (640f, 540f), 0.9f, Swell);
                    s.Noise(0f, 1.4f, 260f, 160f, 0.8f, t => 0.35f * Swell(t / 1.4f));
                    break;
                case SoundId.HeavyStep:
                    s.Tone(0f, 0.3f, 82f, 36f, t => Decay(t, 0.07f));
                    s.Noise(0f, 0.2f, 380f, 120f, 0.7f, t => 0.6f * Decay(t, 0.035f));
                    break;
                case SoundId.Slam:
                    s.Tone(0f, 0.5f, 120f, 34f, t => 1.1f * Decay(t, 0.12f));
                    s.Noise(0f, 0.5f, 1400f, 180f, 0.7f, t => 0.9f * Decay(t, 0.08f));
                    s.Noise(0.06f, 0.45f, 2600f, 900f, 1f, t => 0.2f * Decay(t, 0.12f)); // debris
                    break;
                case SoundId.PlayerHurt:
                    s.Voice(0f, 0.24f, 185f * s.Vary(0.1f), 120f, (720f, 560f), (1200f, 1000f), 0.2f, Swell);
                    s.Tone(0f, 0.1f, 150f, 70f, t => 0.6f * Decay(t, 0.03f));
                    break;
                case SoundId.PlayerDeath:
                    s.Voice(0f, 0.8f, 190f, 80f, (740f, 420f), (1200f, 800f), 0.3f, Swell);
                    s.Tone(0.7f, 0.35f, 100f, 42f, t => 0.8f * Decay(t, 0.08f));
                    s.Noise(0.7f, 0.3f, 450f, 150f, 0.8f, t => 0.6f * Decay(t, 0.05f));
                    break;
                case SoundId.Dodge: // whoosh
                    s.Noise(0f, 0.3f, 500f, 2600f, 1.4f, t => Swell(t / 0.3f));
                    break;
                case SoundId.Deploy: // servo whirr and a clunk as it locks
                    s.Tone(0f, 0.2f, 220f, 640f, t => 0.3f * Swell(t / 0.2f), harmonics: 4);
                    s.Noise(0.2f, 0.15f, 1700f, 700f, 1.5f, t => 0.8f * Decay(t, 0.025f));
                    s.Tone(0.2f, 0.15f, 240f, 110f, t => 0.8f * Decay(t, 0.035f));
                    break;
                case SoundId.SpikeStab: // blades scraping out
                    s.Noise(0f, 0.12f, 3000f, 5200f, 3f, t => 0.8f * Swell(t / 0.12f));
                    foreach (float pitch in new[] { 2100f, 3170f, 4350f })
                    {
                        s.Tone(0.03f, 0.22f, pitch * s.Vary(0.04f), pitch, t => 0.22f * Decay(t, 0.05f));
                    }
                    break;
                case SoundId.Shockwave: // deep boom with an electric edge
                    s.Tone(0f, 0.9f, 150f, 30f, t => 1.1f * Decay(t, 0.22f));
                    s.Noise(0f, 0.8f, 3000f, 200f, 0.8f, t => 0.7f * Decay(t, 0.15f));
                    s.Tone(0f, 0.4f, 900f, 180f, t => 0.25f * Decay(t, 0.1f), harmonics: 3);
                    break;
                case SoundId.UpgradeOffer:
                    s.Bell(0f, 659.3f, 0.6f);
                    s.Bell(0.12f, 987.8f, 0.7f);
                    break;
                case SoundId.UpgradeTaken:
                    s.Bell(0f, 523.3f, 0.6f);
                    s.Bell(0.08f, 659.3f, 0.6f);
                    s.Bell(0.16f, 784f, 0.6f);
                    s.Bell(0.24f, 1046.5f, 0.7f);
                    break;
                case SoundId.Coin: // two quick bright pings
                    s.Tone(0f, 0.06f, 1320f, 1320f, t => 0.7f * Decay(t, 0.025f), harmonics: 2);
                    s.Tone(0.045f, 0.11f, 1980f * s.Vary(0.01f), 1980f, t => Decay(t, 0.03f));
                    break;
                case SoundId.LevelUp: // a brassy run up, then a held chord
                    float[] run = { 329.6f, 415.3f, 493.9f };
                    for (int i = 0; i < run.Length; i++)
                    {
                        s.Tone(i * 0.09f, 0.13f, run[i], run[i], t => 0.5f * Swell(t / 0.13f), harmonics: 6);
                    }
                    foreach (float note in new[] { 493.9f, 659.3f, 830.6f })
                    {
                        s.Tone(0.27f, 0.8f, note * s.Vary(0.003f), note, t => 0.35f * Decay(t, 0.35f), harmonics: 5);
                    }
                    break;
                case SoundId.Crowd: // a studio audience: a wash of noise, whoops and claps
                    s.Noise(0f, 1.8f, 900f, 1300f, 0.9f, t => 0.55f * Swell(t / 1.8f));
                    s.Noise(0f, 1.8f, 2600f, 2100f, 1.2f, t => 0.25f * Swell(t / 1.8f));
                    for (int i = 0; i < 7; i++)
                    {
                        float pitch = 260f * s.Vary(0.45f);
                        s.Voice(0.06f * i * s.Vary(0.5f), 0.9f * s.Vary(0.3f), pitch, pitch * 1.3f * s.Vary(0.1f),
                            (600f, 850f), (1300f, 1700f), 0.15f, u => 0.12f * Swell(u));
                    }
                    for (int i = 0; i < 40; i++)
                    {
                        float at = 0.15f + i * 0.036f * s.Vary(0.1f);
                        s.Noise(at, 0.03f, 1800f * s.Vary(0.35f), 1500f, 1.5f, t => 0.3f * Decay(t, 0.007f) * Swell(at / 1.8f));
                    }
                    break;
                case SoundId.Click:
                    s.Tone(0f, 0.05f, 1100f, 700f, t => Decay(t, 0.01f));
                    break;
                case SoundId.RoundWon:
                    s.Bell(0f, 392f, 0.6f);
                    s.Bell(0.16f, 523.3f, 0.6f);
                    s.Bell(0.32f, 659.3f, 0.6f);
                    s.Bell(0.5f, 784f, 0.7f);
                    s.Bell(0.5f, 1046.5f, 0.5f);
                    break;
                case SoundId.Howl: // up, then a long hold that sinks away
                    s.Voice(0f, 0.4f, 210f * s.Vary(0.1f), 430f, (420f, 620f), (900f, 1100f), 0.15f, u => 0.9f * MathF.Sqrt(u) * (1f - 0.3f * u));
                    s.Voice(0.36f, 1f, 430f, 330f, (620f, 480f), (1100f, 900f), 0.1f, u => 0.8f * MathF.Sqrt(1f - u));
                    break;
                case SoundId.Beep: // two or three tones of machine chatter
                    for (int i = 0; i < 3; i++)
                    {
                        float pitch = 620f * s.Vary(0.45f);
                        s.Tone(i * 0.13f, 0.1f, pitch, pitch, t => 0.6f * Swell(t / 0.1f), harmonics: 5);
                    }
                    break;
                case SoundId.Squelch: // a wet plop
                    s.Noise(0f, 0.3f, 900f, 260f, 2.5f, t => 0.9f * Swell(t / 0.3f));
                    s.Tone(0f, 0.16f, 150f * s.Vary(0.2f), 420f, t => 0.7f * Swell(t / 0.16f));
                    s.Tone(0.17f, 0.2f, 330f, 110f, t => 0.6f * Decay(t, 0.06f));
                    break;
                case SoundId.Warble: // a wavering space-age whistle
                    for (int i = 0; i < 6; i++)
                    {
                        float low = 420f * s.Vary(0.12f), high = 760f * s.Vary(0.12f);
                        s.Tone(i * 0.14f, 0.16f, i % 2 == 0 ? low : high, i % 2 == 0 ? high : low, t => 0.6f * Swell(t / 0.16f), harmonics: 2);
                    }
                    break;
                case SoundId.Zap: // ray gun
                    s.Tone(0f, 0.35f, 1500f * s.Vary(0.1f), 180f, t => 0.8f * Decay(t, 0.09f), harmonics: 3);
                    s.Noise(0f, 0.2f, 3200f, 700f, 1.2f, t => 0.4f * Decay(t, 0.05f));
                    break;
                case SoundId.Blink: // sucked in, then a pop
                    s.Noise(0f, 0.22f, 400f, 3000f, 2f, t => 0.7f * t / 0.22f);
                    s.Tone(0.2f, 0.2f, 700f, 120f, t => 0.9f * Decay(t, 0.05f));
                    break;
                case SoundId.Scrap: // a machine falling to bits
                    s.Noise(0f, 0.3f, 2600f, 500f, 0.9f, t => 0.9f * Decay(t, 0.07f));
                    foreach (float at in new[] { 0.02f, 0.14f, 0.23f, 0.37f })
                    {
                        float pitch = 900f * s.Vary(0.5f);
                        s.Tone(at, 0.3f, pitch, pitch * 0.96f, t => 0.5f * Decay(t, 0.05f));
                        s.Tone(at, 0.3f, pitch * 2.7f, pitch * 2.6f, t => 0.25f * Decay(t, 0.03f));
                    }
                    break;
                case SoundId.RoundLost:
                    s.Bell(0f, 311.1f, 0.7f);
                    s.Bell(0.25f, 261.6f, 0.7f);
                    s.Bell(0.5f, 196f, 0.8f);
                    s.Tone(0.5f, 1f, 98f, 65f, t => 0.5f * Decay(t, 0.3f));
                    break;
            }
        }

        private static float Decay(float t, float seconds) => MathF.Exp(-t / seconds);

        // Rises quickly and falls away slowly, over u from 0 to 1.
        private static float Swell(float u) => MathF.Sin(MathF.PI * MathF.Pow(Math.Clamp(u, 0f, 1f), 0.6f));

        /// <summary>The sound being built. Pitches and filters glide from one frequency to another.</summary>
        private sealed class Mix
        {
            private readonly float[] _samples;
            private readonly Random _random;

            public Mix(float seconds, int seed)
            {
                _samples = new float[(int)(seconds * SampleRate)];
                _random = new Random(seed);
            }

            /// <summary>A multiplier up to this far either side of 1.</summary>
            public float Vary(float amount) => 1f + amount * RandomSample();

            public void Tone(float start, float length, float from, float to, Func<float, float> volume, int harmonics = 1)
            {
                float phase = 0f;
                Each(start, length, (t, u) =>
                {
                    phase += Glide(from, to, u) / SampleRate;
                    float wave = 0f;
                    for (int h = 1; h <= harmonics; h++) wave += MathF.Sin(MathF.Tau * phase * h) / h;
                    return wave * volume(t);
                });
            }

            public void Noise(float start, float length, float from, float to, float sharpness, Func<float, float> volume)
            {
                var band = new BandPass();
                Each(start, length, (t, u) => 2f * band.Next(RandomSample(), Glide(from, to, u), sharpness) * volume(t));
            }

            public void Bell(float start, float pitch, float volume)
            {
                float length = _samples.Length / (float)SampleRate - start;
                Tone(start, length, pitch, pitch, t => volume * Decay(t, 0.18f));
                Tone(start, length, pitch * 2f, pitch * 2f, t => volume * 0.35f * Decay(t, 0.1f));
                Tone(start, length, pitch * 3.01f, pitch * 3.01f, t => volume * 0.15f * Decay(t, 0.05f));
            }

            /// <summary>A throat: a rough buzz and some breath, through two gliding mouth resonances.</summary>
            public void Voice(float start, float length, float from, float to, (float From, float To) mouth,
                (float From, float To) tongue, float roughness, Func<float, float> volume)
            {
                BandPass low = new(), high = new();
                float phase = 0f, wobble = 0f;
                Each(start, length, (t, u) =>
                {
                    wobble += 0.004f * (RandomSample() - wobble);
                    phase += Glide(from, to, u) * (1f + 2.5f * roughness * wobble + 0.03f * MathF.Sin(MathF.Tau * 5f * t)) / SampleRate;
                    float buzz = 2f * (phase - MathF.Floor(phase)) - 1f;
                    buzz *= 1f - 0.5f * roughness * (0.5f + 0.5f * MathF.Sin(MathF.Tau * 27f * t)); // gurgle
                    float air = buzz + 0.3f * RandomSample();
                    float voice = 1.6f * low.Next(air, Glide(mouth.From, mouth.To, u), 4f)
                        + 0.8f * high.Next(air, Glide(tongue.From, tongue.To, u), 5f) + 0.15f * buzz;
                    return MathF.Tanh(1.5f * voice) * volume(u);
                });
            }

            /// <summary>Evens out the level and fades both ends, so that nothing clips or clicks.</summary>
            public float[] Finish()
            {
                float mean = 0f, loudest = 0f;
                foreach (float sample in _samples) mean += sample / _samples.Length;
                int fade = (int)(FadeSeconds * SampleRate);
                for (int i = 0; i < _samples.Length; i++)
                {
                    float edge = Math.Min(1f, Math.Min((i + 1) * 8f, _samples.Length - 1 - i) / fade); // quick in, so hits stay sharp
                    _samples[i] = (_samples[i] - mean) * edge;
                    loudest = Math.Max(loudest, Math.Abs(_samples[i]));
                }
                for (int i = 0; i < _samples.Length; i++) _samples[i] *= Peak / loudest;
                return _samples;
            }

            private void Each(float start, float length, Func<float, float, float> sample)
            {
                int first = (int)(start * SampleRate), count = (int)(length * SampleRate);
                for (int i = 0; i < count && first + i < _samples.Length; i++)
                {
                    _samples[first + i] += sample(i / (float)SampleRate, i / (float)count);
                }
            }

            private float RandomSample() => _random.NextSingle() * 2f - 1f;

            private static float Glide(float from, float to, float u) => from * MathF.Pow(to / from, u);
        }

        /// <summary>Keeps sound near one frequency. Higher sharpness means a narrower band.</summary>
        private sealed class BandPass
        {
            private float _a, _b;

            public float Next(float input, float frequency, float sharpness)
            {
                float g = MathF.Tan(MathF.PI * frequency / SampleRate), k = 1f / sharpness;
                float band = (_a + g * (input - _b)) / (1f + g * (g + k));
                float low = _b + g * band;
                _a = 2f * band - _a;
                _b = 2f * low - _b;
                return band * k;
            }
        }
    }
}
