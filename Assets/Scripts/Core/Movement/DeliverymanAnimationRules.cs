using System;

namespace BlindDelivery.Core.Movement
{
    /// <summary>
    /// Maps movement states to the deliveryman's walk cycle. Kept out of the view so the mapping
    /// is testable across every enum value and the animator contract has one owner.
    /// </summary>
    public static class DeliverymanAnimationRules
    {
        public static bool WalkCycle(MovementState state)
        {
            switch (state)
            {
                case MovementState.Walking:
                case MovementState.Slowed:
                case MovementState.Turning:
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
