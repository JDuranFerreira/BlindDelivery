using System;

namespace BlindDelivery.Core.Items
{
    /// <summary>
    /// The part of a guidance object's shape that interactions use: its horizontal span and its
    /// vertical band. Gameplay supplies this from the physics shape, never from sprite art, so
    /// transparent padding above a pad cannot fire the spring.
    /// </summary>
    public readonly struct InteractionFootprint
    {
        public float CenterX { get; }
        public float HalfWidth { get; }
        public float MinY { get; }
        public float MaxY { get; }

        public InteractionFootprint(float centerX, float halfWidth, float minY, float maxY)
        {
            if (halfWidth < 0f) throw new ArgumentOutOfRangeException(nameof(halfWidth));
            if (maxY < minY) throw new ArgumentOutOfRangeException(nameof(maxY), "MaxY must not be below MinY.");

            CenterX = centerX;
            HalfWidth = halfWidth;
            MinY = minY;
            MaxY = maxY;
        }
    }
}
