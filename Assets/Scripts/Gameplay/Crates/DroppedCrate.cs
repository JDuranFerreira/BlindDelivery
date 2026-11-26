using BlindDelivery.Core.Crates;
using UnityEngine;

namespace BlindDelivery.Gameplay.Crates
{
    /// <summary>
    /// Visual for a crate knocked off the carried stack: it falls straight through the map and
    /// disappears. It has no solid and never lands — the level must not gain a pickup-able box.
    /// </summary>
    public sealed class DroppedCrate : MonoBehaviour
    {
        float gravity;
        float levelBottomY;
        float fallOutMargin;
        float velocity;

        public bool Disappeared { get; private set; }

        public void Initialize(float fallGravity, float levelBottomYY, float margin)
        {
            gravity = fallGravity;
            levelBottomY = levelBottomYY;
            fallOutMargin = margin;
        }

        /// <summary>One visual step. Returns true once the box is past the world and can be destroyed.</summary>
        public bool Step(float deltaTime)
        {
            if (Disappeared) return true;

            velocity = CrateFallRules.Integrate(velocity, gravity, deltaTime);
            Vector3 position = transform.position;
            position.y += velocity * deltaTime;
            transform.position = position;

            if (!CrateFallRules.IsOutOfWorld(position.y, levelBottomY, fallOutMargin)) return false;

            Disappeared = true;
            return true;
        }
    }
}
