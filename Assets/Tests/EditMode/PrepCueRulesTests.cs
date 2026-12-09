using BlindDelivery.Core.Audio;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>The countdown cues are fixed-step decisions, so they are tested without Unity time.</summary>
    public sealed class PrepCueRulesTests
    {
        [Test]
        public void FirstCountdownStep_IsNotACrossing()
        {
            Assert.That(PrepCueRules.ForRemaining(3f, 2.98f), Is.EqualTo(PrepCue.None));
        }

        [Test]
        public void WholeSecondCrossing_TicksOnce()
        {
            Assert.That(PrepCueRules.ForRemaining(2.01f, 1.99f), Is.EqualTo(PrepCue.Tick));
            Assert.That(PrepCueRules.ForRemaining(1.99f, 1.97f), Is.EqualTo(PrepCue.None));
        }

        [Test]
        public void ReachingZero_GoesOnce()
        {
            Assert.That(PrepCueRules.ForRemaining(0.02f, 0f), Is.EqualTo(PrepCue.Go));
            Assert.That(PrepCueRules.ForRemaining(0f, 0f), Is.EqualTo(PrepCue.None));
        }

        [Test]
        public void InvalidOrOutOfOrderSamples_AreSilent()
        {
            Assert.That(PrepCueRules.ForRemaining(0f, 2f), Is.EqualTo(PrepCue.None));
            Assert.That(PrepCueRules.ForRemaining(float.NaN, 2f), Is.EqualTo(PrepCue.None));
            Assert.That(PrepCueRules.ForRemaining(2f, float.NaN), Is.EqualTo(PrepCue.None));
        }
    }
}
