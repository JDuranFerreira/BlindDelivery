using BlindDelivery.Core.Audio;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class AmbienceCueRulesTests
    {
        [Test]
        public void KnownDistricts_MapToTheirLoop()
        {
            Assert.That(AmbienceCueRules.ForWorld("Downtown1"), Is.EqualTo(AudioCueKeys.AmbientDowntown));
            Assert.That(AmbienceCueRules.ForWorld("MachineryWorks"), Is.EqualTo(AudioCueKeys.AmbientMachinery));
            Assert.That(AmbienceCueRules.ForWorld("MountainsTraining"), Is.EqualTo(AudioCueKeys.AmbientIndustrial));
        }

        [Test]
        public void UnknownOrMissingWorlds_UseIndustrialAmbience()
        {
            Assert.That(AmbienceCueRules.ForWorld("Anywhere"), Is.EqualTo(AudioCueKeys.AmbientIndustrial));
            Assert.That(AmbienceCueRules.ForWorld(null), Is.EqualTo(AudioCueKeys.AmbientIndustrial));
        }
    }
}
