using BlindDelivery.Core.Movement;
using UnityEngine;

namespace BlindDelivery.Gameplay.Movement
{
    /// <summary>
    /// Renders the deliveryman's facing direction. The state machine owns the logical facing;
    /// this view only mirrors the sprite, so visuals never drive gameplay rules.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class DeliverymanView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;

        IMovementStateProvider stateProvider;
        Animator animator;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        public void Configure(IMovementStateProvider provider)
        {
            stateProvider = provider;
        }

        void LateUpdate()
        {
            if (stateProvider != null && spriteRenderer != null)
            {
                spriteRenderer.flipX = stateProvider.Facing < 0;
            }

            // The mapping is a Core rule; this view only forwards it to the Animator.
            if (animator != null && stateProvider != null)
            {
                animator.SetBool("Walking", DeliverymanAnimationRules.WalkCycle(stateProvider.State));
            }
        }
    }
}
