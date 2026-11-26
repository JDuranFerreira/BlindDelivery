using System;

namespace BlindDelivery.Core.Movement
{
    /// <summary>
    /// Maps movement states to the deliveryman's walk cycle. Kept out of the view so the mapping
    /// is testable across every enum value and the animator contract has one owner.
    /// </summary>
    public static class DeliverymanAnimationRules
    {
        /// <summary>Courier is invisible during every other half-period, three times over.</summary>
        public static float FlashAlpha(float elapsed, float halfPeriodSeconds, int flashes)
        {
            float duration = FlashDuration(halfPeriodSeconds, flashes);
            if (duration <= 0f || elapsed < 0f || elapsed >= duration) return 1f;
            int phase = (int)(elapsed / halfPeriodSeconds);
            return (phase & 1) == 1 ? 0f : 1f;
        }

        /// <summary>Total time occupied by <paramref name="flashes"/> full on/off blinks.</summary>
        public static float FlashDuration(float halfPeriodSeconds, int flashes)
            => halfPeriodSeconds <= 0f || flashes <= 0
                ? 0f
                : halfPeriodSeconds * 2f * flashes;

        public static bool WalkCycle(MovementState state)
        {
            switch (state)
            {
                case MovementState.Walking:
                case MovementState.Slowed:
                case MovementState.Turning:
                case MovementState.Climbing:
                    return true;
                case MovementState.Idle:
                case MovementState.Falling:
                case MovementState.Launched:
                case MovementState.Delivered:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown movement state.");
            }
        }
    }
}
