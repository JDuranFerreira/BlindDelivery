using BlindDelivery.Core.Audio;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class AudioMathTests
    {
        [Test]
        public void ToDb_ClampsToTheAudibleRange()
        {
            Assert.That(AudioMath.ToDb(1f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(AudioMath.ToDb(2f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(AudioMath.ToDb(0f), Is.EqualTo(AudioMath.SilenceDb));
            Assert.That(AudioMath.ToDb(-1f), Is.EqualTo(AudioMath.SilenceDb));
        }

        [Test]
        public void Silence_RoundTripsToTrueSilence()
        {
            Assert.That(AudioMath.ToLinear(AudioMath.ToDb(0f)), Is.EqualTo(0f),
                "-80 dB is a one-way clamp: it converts back to zero volume, not a quiet hiss.");
            Assert.That(AudioMath.ToLinear(-200f), Is.EqualTo(0f));
        }

        [Test]
        public void ToLinear_IsTheInverseForAudibleVolumes()
        {
            foreach (float volume in new[] { 0.01f, 0.1f, 0.25f, 0.5f, 1f })
            {
                Assert.That(AudioMath.ToLinear(AudioMath.ToDb(volume)), Is.EqualTo(volume).Within(0.0001f));
            }
        }

        [Test]
        public void EffectiveVolume_ComposesMuteAndDuck()
        {
            Assert.That(AudioMath.EffectiveVolume(0.8f, true, 1f), Is.Zero);
            Assert.That(AudioMath.EffectiveVolume(0.8f, false, 0.5f), Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(AudioMath.EffectiveVolume(2f, false, 2f), Is.EqualTo(1f));
            Assert.That(AudioMath.EffectiveVolume(-1f, false, 1f), Is.Zero);
        }
    }
}
