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
        Color baseColor;
        float flashElapsed = -1f;
        float flashHalfPeriod;
        int flashCount;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        /// <summary>Starts a crate-loss blink. Timing comes from the Core animation rule.</summary>
        public void PlayCrateLossFlash(int flashes, float halfPeriodSeconds)
        {
            if (spriteRenderer == null) return;
            flashCount = Mathf.Max(0, flashes);
            flashHalfPeriod = Mathf.Max(0f, halfPeriodSeconds);
            flashElapsed = 0f;
            ApplyFlash(DeliverymanAnimationRules.FlashAlpha(0f, flashHalfPeriod, flashCount));
        }

        void ApplyFlash(float alpha)
        {
            spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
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

            if (spriteRenderer != null && flashElapsed >= 0f)
            {
                float duration = DeliverymanAnimationRules.FlashDuration(flashHalfPeriod, flashCount);
                if (duration <= 0f || flashElapsed >= duration)
                {
                    flashElapsed = -1f;
                    spriteRenderer.color = baseColor;
                }
                else
                {
                    ApplyFlash(DeliverymanAnimationRules.FlashAlpha(flashElapsed, flashHalfPeriod, flashCount));
                    flashElapsed += Time.deltaTime;
                }
            }
        }
    }
}
