namespace BlindDelivery.Core.Crates
{
    /// <summary>
    /// Pure maths for a lost crate's visual fall and despawn (GDD §3). A lost box never lands:
    /// it falls through the world and disappears, so no pickup-able crate appears on the floor.
    /// </summary>
    public static class CrateFallRules
    {
        /// <summary>Velocity after one step of gravity; downward is negative.</summary>
        public static float Integrate(float velocity, float gravity, float deltaTime)
            => velocity - gravity * deltaTime;

        /// <summary>True once a box is past the level's lowest solid plus a margin.</summary>
        public static bool IsOutOfWorld(float y, float levelBottomY, float margin)
            => y < levelBottomY - margin;
    }
}
