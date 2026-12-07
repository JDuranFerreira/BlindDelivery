using UnityEngine;

namespace BlindDelivery.Gameplay.Items
{
    /// <summary>
    /// Two-sprite placement presentation for any guidance item: show the UI sprite while dragging,
    /// play the shared Unity <c>destroyCrate</c> AnimationClip on a foreground animation renderer when
    /// it reaches the floor, then show the in-game sprite on the midground item renderer. Gameplay
    /// and physics are unaffected; this only changes renderer sprites and layers.
    ///
    /// The item SpriteRenderer lives on the Middleground layer and shows the item sprite immediately
    /// when the item settles. The animation SpriteRenderer lives on a child GameObject ("ArrivalAnimation")
    /// on the Foreground layer and shows the destroyCrate frames while the animation plays.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ItemArrivalAnimation : MonoBehaviour
    {
        public const string DestroyCrateTrigger = "destroyCrate";
        public const string DestroyCrateState = "destroyCrate";
        public const string IdleState = "Idle";

        /// <summary>Item renderer on the Middleground layer; shows uiSprite while dragging, inGameSprite once settled.</summary>
        [SerializeField] SpriteRenderer spriteRenderer;
        /// <summary>Animation renderer on a Foreground child; shows destroyCrate frames while the arrival animation plays.</summary>
        [SerializeField] SpriteRenderer animationRenderer;
        [SerializeField] Sprite uiSprite;
        [SerializeField] Sprite inGameSprite;
        [SerializeField] Animator animator;

        bool playing;
        bool triggerPending;

        public Sprite UiSprite => uiSprite;
        public Sprite InGameSprite => inGameSprite;
        public Animator Animator => animator;
        public SpriteRenderer ItemRenderer => spriteRenderer;
        public SpriteRenderer AnimationRenderer => animationRenderer;
        public bool IsPlaying => playing;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            // Ensure a Foreground animation renderer child exists for the destroyCrate animation.
            // Shipped prefabs carry this child; it is created at runtime as a fallback for older prefabs.
            if (animationRenderer == null)
            {
                var child = transform.Find("ArrivalAnimation");
                if (child == null)
                {
                    var go = new GameObject("ArrivalAnimation");
                    go.transform.SetParent(transform, false);
                    child = go.transform;
                }
                animationRenderer = child.GetComponent<SpriteRenderer>();
                if (animationRenderer == null) animationRenderer = child.gameObject.AddComponent<SpriteRenderer>();
                animationRenderer.sortingLayerName = "Foreground";
                animationRenderer.sortingOrder = 0;
                animationRenderer.enabled = false;
            }

            // Item renderer lives on the Middleground layer.
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "Middleground";
                spriteRenderer.sortingOrder = 0;
            }

            if (inGameSprite == null && spriteRenderer != null) inGameSprite = spriteRenderer.sprite;
            if (uiSprite == null) uiSprite = inGameSprite;
        }

        void Update()
        {
            if (!triggerPending || animator == null) return;
            triggerPending = false;
            // The item sprite was already set to inGameSprite by PlayDestroyCrate(); do not
            // overwrite it here. The destroyCrate animation plays on the separate animationRenderer.
            if (animationRenderer != null)
            {
                animationRenderer.enabled = true;
                animationRenderer.sprite = null;
            }
            animator.ResetTrigger(DestroyCrateTrigger);
            animator.SetTrigger(DestroyCrateTrigger);
        }

        /// <summary>Shows the UI sprite used by the toolbar/drag preview.</summary>
        public void ShowUiSprite()
        {
            playing = false;
            triggerPending = false;
            if (animator != null)
            {
                animator.ResetTrigger(DestroyCrateTrigger);
                animator.Play(IdleState, 0, 0f);
            }

            if (spriteRenderer != null && uiSprite != null) spriteRenderer.sprite = uiSprite;
            if (animationRenderer != null)
            {
                animationRenderer.enabled = false;
                animationRenderer.sprite = null;
            }
        }

        /// <summary>Plays Unity <c>destroyCrate</c> on the foreground animation renderer, then swaps to the in-game sprite.
        /// The in-game sprite appears on the midground item renderer at the same time the animation starts.
        /// Returns false if already playing.</summary>
        public bool PlayDestroyCrate()
        {
            if (playing) return false;
            if (spriteRenderer == null) return false;

            if (animator == null)
            {
                // Keep renderer-only tests/simple prefabs safe; shipped GuidanceItems always carry an Animator.
                ShowInGameSprite();
                return true;
            }

            playing = true;
            animator.ResetTrigger(DestroyCrateTrigger);

            // Item appears immediately on the midground item renderer, at the same time
            // the destroyCrate animation starts on the foreground animation renderer.
            if (inGameSprite != null) spriteRenderer.sprite = inGameSprite;

            // Animation plays on the foreground animation renderer.
            if (animationRenderer != null)
            {
                animationRenderer.enabled = true;
                animationRenderer.sprite = null;
            }

            triggerPending = true;
            return true;
        }

        /// <summary>Animation Event at the end of <c>destroyCrate</c>; also used for immediate in-game placement.</summary>
        public void ShowInGameSprite()
        {
            playing = false;
            triggerPending = false;
            if (animator != null)
            {
                animator.ResetTrigger(DestroyCrateTrigger);
                animator.Play(IdleState, 0, 0f);
            }

            if (spriteRenderer == null) return;
            if (inGameSprite != null) spriteRenderer.sprite = inGameSprite;

            if (animationRenderer != null)
            {
                animationRenderer.enabled = false;
                animationRenderer.sprite = null;
            }
        }
    }
}
