using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Survivors.Tests
{
    public class SoundSynthTests
    {
        public static IEnumerable<object[]> AllSounds => Enum.GetValues<SoundId>().Select(id => new object[] { id });

        [Theory]
        [MemberData(nameof(AllSounds))]
        public void Sound_IsAudible_AndDoesNotClipOrClick(SoundId id)
        {
            for (int variant = 0; variant < SoundSynth.Variants; variant++)
            {
                float[] samples = SoundSynth.Render(id, variant);
                Assert.All(samples, s => Assert.True(float.IsFinite(s)));
                Assert.Equal(SoundSynth.Peak, samples.Max(MathF.Abs), 3);
                Assert.True(MathF.Sqrt(samples.Average(s => s * s)) > 0.03f, "almost silent");
                Assert.InRange(samples.Length / (float)SoundSynth.SampleRate, 0.05f, 2f);
                Assert.InRange(samples[0], -0.35f, 0.35f);
                Assert.InRange(samples[^1], -0.01f, 0.01f);
            }
        }

        [Fact]
        public void Variants_Differ_ButAreRepeatable()
        {
            Assert.NotEqual(SoundSynth.Render(SoundId.Groan, 0), SoundSynth.Render(SoundId.Groan, 1));
            Assert.Equal(SoundSynth.Render(SoundId.Groan, 0), SoundSynth.Render(SoundId.Groan, 0));
        }

        [Fact]
        public void BigEnemies_SoundDeeperThanSmallOnes()
        {
            Assert.True(Brightness(SoundId.Roar) < Brightness(SoundId.Groan));
            Assert.True(Brightness(SoundId.Groan) < Brightness(SoundId.Screech));
        }

        // How fast the wave moves for its loudness: higher for higher-pitched sounds.
        private static float Brightness(SoundId id)
        {
            float[] samples = SoundSynth.Render(id, 0);
            return samples.Zip(samples.Skip(1)).Sum(p => MathF.Pow(p.First - p.Second, 2f)) / samples.Sum(s => s * s);
        }
    }
}
