namespace BlindDelivery.Core.Haptics
{
    /// <summary>One vibration step: <see cref="OnMs"/> of buzz at <see cref="Intensity"/>, then <see cref="OffMs"/> of silence.</summary>
    public readonly struct HapticStep
    {
        public readonly int OnMs;
        public readonly int OffMs;
        public readonly float Intensity;

        public HapticStep(int onMs, int offMs, float intensity)
        {
            OnMs = onMs;
            OffMs = offMs;
            Intensity = intensity;
        }
    }

    /// <summary>Engine-free description of one cue from GDD §9. Durations are milliseconds.</summary>
    public sealed class HapticPatternSpec
    {
        public HapticPatternSpec(params HapticStep[] steps)
        {
            Steps = steps ?? new HapticStep[0];
        }

        public HapticStep[] Steps { get; }

        public int TotalMs
        {
            get
            {
                int total = 0;
                foreach (HapticStep step in Steps) total += step.OnMs + step.OffMs;
                return total;
            }
        }
    }

    /// <summary>
    /// The haptic vocabulary from GDD §9 as data, not engine calls. Keeping it in Core means the
    /// patterns are unit-testable and a platform backend only has to play steps, not invent them.
    /// </summary>
    public static class HapticPatterns
    {
        static readonly HapticPatternSpec EdgeWarningSpec = new HapticPatternSpec(
            new HapticStep(30, 25, 0.4f),
            new HapticStep(35, 20, 0.7f),
            new HapticStep(45, 0, 1f));

        static readonly HapticPatternSpec LedgeDetectedSpec = new HapticPatternSpec(
            new HapticStep(25, 0, 0.5f));

        static readonly HapticPatternSpec SlowPulseSpec = new HapticPatternSpec(
            new HapticStep(80, 0, 0.5f));

        static readonly HapticPatternSpec ItemPlacedSpec = new HapticPatternSpec(
            new HapticStep(45, 0, 0.5f));

        static readonly HapticPatternSpec BeaconSpec = new HapticPatternSpec(
            new HapticStep(60, 0, 0.6f));

        static readonly HapticPatternSpec EmptySpec = new HapticPatternSpec();

        static readonly HapticPatternSpec CrateLostSpec = new HapticPatternSpec(
            new HapticStep(120, 60, 1f),
            new HapticStep(180, 0, 1f));

        static readonly HapticPatternSpec DeliveredSpec = new HapticPatternSpec(
            new HapticStep(35, 30, 0.9f),
            new HapticStep(35, 30, 0.9f),
            new HapticStep(45, 0, 1f));

        /// <summary>Never returns null; an unknown enum value is an empty, no-op pattern.</summary>
        public static HapticPatternSpec Get(HapticPattern pattern)
        {
            switch (pattern)
            {
                case HapticPattern.EdgeWarning: return EdgeWarningSpec;
                case HapticPattern.LedgeDetected: return LedgeDetectedSpec;
                case HapticPattern.SlowPulse: return SlowPulseSpec;
                case HapticPattern.CrateLost: return CrateLostSpec;
                case HapticPattern.CratesDelivered: return DeliveredSpec;
                case HapticPattern.ItemPlaced: return ItemPlacedSpec;
                case HapticPattern.BeaconLeft: return BeaconSpec;
                case HapticPattern.BeaconRight: return BeaconSpec;
                default: return EmptySpec;
            }
        }

        /// <summary>
        /// Combines the cue's emphasis with the player's global intensity setting. Both inputs are
        /// clamped to 0..1 so a bad caller can never request a negative or over-driven pulse.
        /// </summary>
        public static float Scale(HapticPattern pattern, float emphasis, float playerIntensity)
        {
            if (emphasis <= 0f || playerIntensity <= 0f) return 0f;
            if (emphasis > 1f) emphasis = 1f;
            if (playerIntensity > 1f) playerIntensity = 1f;
            return emphasis * playerIntensity;
        }
    }
}
