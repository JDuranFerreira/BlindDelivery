using System.Collections.Generic;
using NUnit.Framework;
using BlindDelivery.Core.Haptics;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>The GDD §9 cue vocabulary must stay distinct and bounded without an engine.</summary>
    public class HapticPatternsTests
    {
        [Test]
        public void EveryCue_HasAtLeastOneValidStep()
        {
            foreach (HapticPattern pattern in System.Enum.GetValues(typeof(HapticPattern)))
            {
                HapticPatternSpec spec = HapticPatterns.Get(pattern);
                Assert.That(spec, Is.Not.Null, pattern.ToString());
                Assert.That(spec.Steps.Length, Is.GreaterThan(0), pattern.ToString());

                foreach (HapticStep step in spec.Steps)
                {
                    Assert.That(step.OnMs, Is.GreaterThan(0), pattern.ToString());
                    Assert.That(step.OffMs, Is.GreaterThanOrEqualTo(0), pattern.ToString());
                    Assert.That(step.Intensity, Is.InRange(0f, 1f), pattern.ToString());
                }
            }
        }

        [Test]
        public void EdgeWarning_IsThreePulsesOfIncreasingIntensity()
        {
            HapticStep[] steps = HapticPatterns.Get(HapticPattern.EdgeWarning).Steps;

            Assert.That(steps.Length, Is.EqualTo(3));
            Assert.That(steps[0].Intensity, Is.LessThan(steps[1].Intensity));
            Assert.That(steps[1].Intensity, Is.LessThan(steps[2].Intensity));
        }

        [Test]
        public void CueCharacter_MatchesTheDesignDoc()
        {
            Assert.That(HapticPatterns.Get(HapticPattern.CrateLost).Steps.Length, Is.EqualTo(2));
            Assert.That(HapticPatterns.Get(HapticPattern.CratesDelivered).Steps.Length, Is.EqualTo(3));
            Assert.That(HapticPatterns.Get(HapticPattern.LedgeDetected).Steps.Length, Is.EqualTo(1));
            Assert.That(HapticPatterns.Get(HapticPattern.BeaconLeft).TotalMs,
                Is.EqualTo(HapticPatterns.Get(HapticPattern.BeaconRight).TotalMs));
        }

        [Test]
        public void TotalMs_IsTheSumOfAllSteps()
        {
            HapticPatternSpec spec = HapticPatterns.Get(HapticPattern.EdgeWarning);
            int expected = 0;
            foreach (HapticStep step in spec.Steps) expected += step.OnMs + step.OffMs;

            Assert.That(spec.TotalMs, Is.EqualTo(expected));
        }

        [Test]
        public void Scale_ClampsAndCombinesBothInputs()
        {
            Assert.That(HapticPatterns.Scale(HapticPattern.EdgeWarning, 2f, 0.5f), Is.EqualTo(0.5f));
            Assert.That(HapticPatterns.Scale(HapticPattern.EdgeWarning, 0.5f, 2f), Is.EqualTo(0.5f));
            Assert.That(HapticPatterns.Scale(HapticPattern.EdgeWarning, 0.5f, 0.4f), Is.EqualTo(0.2f));
            Assert.That(HapticPatterns.Scale(HapticPattern.EdgeWarning, 0f, 1f), Is.Zero);
            Assert.That(HapticPatterns.Scale(HapticPattern.EdgeWarning, 0.5f, -1f), Is.Zero);
        }

        [Test]
        public void UnknownCue_IsAnEmptyNoOp()
        {
            HapticPatternSpec spec = HapticPatterns.Get((HapticPattern)999);
            Assert.That(spec.Steps, Is.Empty);
            Assert.That(spec.TotalMs, Is.Zero);
        }
    }
}
