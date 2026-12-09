using System;

namespace BlindDelivery.Core.Audio
{
    /// <summary>The audible markers inside the prep countdown.</summary>
    public enum PrepCue
    {
        None,
        Tick,
        Go,
    }

    /// <summary>
    /// Decides when a countdown cue fires from two fixed-step samples, so the audio bridge does
    /// not have to guess from a float remaining-time value. Pure C# and engine-free: the ticks
    /// are stable even when a frame owes several fixed steps.
    /// </summary>
    public static class PrepCueRules
    {
        /// <summary>
        /// A tick on each whole-second crossing; Go once when the countdown reaches zero.
        /// The first sample of a countdown (duration -> just below it) is not a crossing.
        /// </summary>
        public static PrepCue ForRemaining(float previousSeconds, float remainingSeconds)
        {
            if (remainingSeconds <= 0f)
            {
                return previousSeconds > 0f ? PrepCue.Go : PrepCue.None;
            }

            if (previousSeconds <= 0f || float.IsNaN(previousSeconds) || float.IsNaN(remainingSeconds))
            {
                return PrepCue.None;
            }

            int before = (int)Math.Ceiling(previousSeconds);
            int after = (int)Math.Ceiling(remainingSeconds);
            return before > after ? PrepCue.Tick : PrepCue.None;
        }
    }
}
