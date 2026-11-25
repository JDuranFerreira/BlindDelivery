using System;

namespace BlindDelivery.Core.Movement
{
    /// <summary>
    /// Measures a single fall from its origin to the landing point. A launch rises first, so the
    /// origin advances to the apex while vertical velocity is non-negative; the crate rule then
    /// sees the real drop instead of the net height change from the spring.
    /// </summary>
    public sealed class FallMeasurement
    {
        readonly float cellSize;
        float originY;
        bool active;

        public FallMeasurement(float cellSize)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));
            this.cellSize = cellSize;
        }

        public bool Active => active;

        public void Begin(float y)
        {
            active = true;
            originY = y;
        }

        /// <summary>Called while airborne; the highest point becomes the fall origin.</summary>
        public void NoteVertical(float y, float velocityY)
        {
            if (active && velocityY >= 0f && y > originY) originY = y;
        }

        /// <summary>Ends the fall and returns its length in whole/half cells, never negative.</summary>
        public float End(float y)
        {
            if (!active) return 0f;
            active = false;
            return Math.Max(0f, (originY - y) / cellSize);
        }
    }
}
