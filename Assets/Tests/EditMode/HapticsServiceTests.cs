using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using BlindDelivery.Core.Events;
using BlindDelivery.Core.Haptics;
using BlindDelivery.Core.Settings;
using BlindDelivery.Services.Events;
using BlindDelivery.Services.Haptics;
using BlindDelivery.Services.Settings;
using BlindDelivery.Tests.EditMode.Fakes;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>
    /// Playback is verified through a recording Pulse override: the Editor has no vibrator, but the
    /// sequencing, gating and intensity rules are the same on a device.
    /// </summary>
    public class HapticsServiceTests
    {
        sealed class RecordingHaptics : HapticsService
        {
            public readonly List<int> Pulses = new List<int>();

            public RecordingHaptics(ISettingsService settings) : base(settings) { }

            public override bool IsSupported => true;

            protected override void Pulse(int milliseconds)
            {
                lock (Pulses) Pulses.Add(milliseconds);
            }

            public int Count { get { lock (Pulses) return Pulses.Count; } }

            public int Last { get { lock (Pulses) return Pulses[Pulses.Count - 1]; } }
        }

        EventBus bus;
        InMemoryPrefsStore prefs;
        SettingsService settings;
        RecordingHaptics haptics;

        [SetUp]
        public void SetUp()
        {
            bus = new EventBus();
            prefs = new InMemoryPrefsStore();
            settings = new SettingsService(bus, prefs);
            haptics = new RecordingHaptics(settings);
        }

        [Test]
        public void VibrationOff_OrZeroIntensity_PlaysNothing()
        {
            settings.VibrationEnabled = false;
            haptics.Play(HapticPattern.EdgeWarning);
            Assert.That(haptics.Count, Is.Zero);

            settings.VibrationEnabled = true;
            settings.HapticIntensity = 0f;
            haptics.Play(HapticPattern.EdgeWarning);
            Assert.That(haptics.Count, Is.Zero);
        }

        [Test]
        public async Task Pattern_PlaysItsDistinctPulseCount()
        {
            haptics.Play(HapticPattern.CratesDelivered);

            await Task.Delay(300);

            Assert.That(haptics.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task Intensity_ScalesPulseDuration()
        {
            haptics.Play(HapticPattern.ItemPlaced, 0.5f);

            await Task.Delay(100);

            Assert.That(haptics.Count, Is.EqualTo(1));
            // 45 ms base * 0.5 cue emphasis * 0.5 step intensity = 11 ms.
            Assert.That(haptics.Last, Is.EqualTo(11));
        }

        [Test]
        public async Task NewCue_SupersedesThePreviousSequence()
        {
            haptics.Play(HapticPattern.EdgeWarning);
            haptics.Play(HapticPattern.ItemPlaced);

            await Task.Delay(300);

            Assert.That(haptics.Count, Is.EqualTo(2), "first pulse of the old cue, then the new tap");
            Assert.That(haptics.Last, Is.EqualTo(22));
        }
    }
}
