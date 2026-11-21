using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Haptics;
using BlindDelivery.Core.Services;
using BlindDelivery.Core.Settings;
using UnityEngine;

namespace BlindDelivery.Services.Haptics
{
    /// <summary>
    /// Mobile haptics behind the Core seam. Desktop and the Editor get a supported=false no-op;
    /// a player who switches vibration off is respected on every cue. GDD §9 patterns are played
    /// as timed pulse sequences: Handheld.Vibrate is one fixed-length pulse, so cue character comes
    /// from pulse count/timing and the duration scales with intensity. iOS Taptic engines and
    /// Android VibrationEffect amplitudes can replace <see cref="Pulse"/> without touching callers.
    /// </summary>
    public class HapticsService : IAppService, IHapticsService
    {
        const string ServiceName = "Haptics";

        readonly ISettingsService settings;
        int playGeneration;

        public HapticsService(ISettingsService settings)
        {
            this.settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
        }

        public string Name => ServiceName;

        public virtual bool IsSupported => Application.isMobilePlatform;

        public Task InitializeAsync(CancellationToken token = default) => Task.CompletedTask;

        public void Play(HapticPattern pattern, float intensity = 1f)
        {
            if (!settings.VibrationEnabled || !IsSupported) return;

            float level = HapticPatterns.Scale(pattern, intensity, settings.HapticIntensity);
            if (level <= 0f) return;

            HapticPatternSpec spec = HapticPatterns.Get(pattern);
            if (spec.Steps.Length == 0) return;

            // A newer cue supersedes the previous sequence; overlapping patterns would read as noise.
            int generation = Interlocked.Increment(ref playGeneration);
            _ = PlaySequenceAsync(spec, level, generation);
        }

        async Task PlaySequenceAsync(HapticPatternSpec spec, float level, int generation)
        {
            foreach (HapticStep step in spec.Steps)
            {
                if (generation != playGeneration) return;

                if (step.Intensity * level > 0.05f)
                {
                    int milliseconds = Mathf.Max(10, Mathf.RoundToInt(step.OnMs * step.Intensity * level));
                    Pulse(milliseconds);
                }

                if (step.OffMs > 0)
                {
                    await Task.Delay(step.OffMs);
                    if (generation != playGeneration) return;
                }
            }
        }

        /// <summary>The one engine call; a native backend can implement amplitudes here later.</summary>
        protected virtual void Pulse(int milliseconds) => Handheld.Vibrate();
    }
}
