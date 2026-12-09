using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Physics;
using UnityEngine;

namespace BlindDelivery.Gameplay.Items
{
    /// <summary>
    /// Squashes a cardbox when the courier lands on it or walks into its side. The collider
    /// follows the sprite frames, except for side contact where it becomes non-solid immediately
    /// so the movement probe cannot report a wall and turn the courier around. The box stays in
    /// the world as a flat, grabbable item; placing it again restores full function.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardboxDestroyEffect : MonoBehaviour
    {
        // Frame heights of cardboxDestroyAnimation.png: bottom pivot fixed, top squashes down.
        static readonly float[] FrameHeights = { 1f, 0.78f, 0.55f, 0.28f, 0.08f };

        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] CoreBody2D body;
        [SerializeField, Min(0.05f)] float duration = 0.5f;
        [SerializeField] Vector2 fullSize = Vector2.one;

        RectLevelGeometry geometry;
        Sprite originalSprite;
        float elapsed;
        int lastFrame = -1;
        bool playing;
        bool finished;
        bool instantNonSolid;

        void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (body == null) body = GetComponent<CoreBody2D>();
            if (spriteRenderer != null) originalSprite = spriteRenderer.sprite;
            geometry = FindAnyObjectByType<RectLevelGeometry>();
        }

        /// <summary>Starts the squash once, from a top landing. Returns true when it actually started.</summary>
        public bool Play() => Play(false);

        /// <summary>
        /// Side contact: stop being a solid before the movement probe runs this fixed step,
        /// then play the same visual squash without growing the physics shape again.
        /// Returns true when it actually started.
        /// </summary>
        public bool CollapseFromSide()
        {
            if (playing || finished) return false;
            Vector2 flat = new Vector2(fullSize.x, fullSize.y * FrameHeights[FrameHeights.Length - 1]);
            body?.ResizeShape(flat);
            body?.SetSolid(false);
            geometry?.Rebuild();
            return Play(true);
        }

        bool Play(bool keepShapeFlat)
        {
            if (playing || finished) return false;
            playing = true;
            instantNonSolid = keepShapeFlat;
            elapsed = 0f;
            lastFrame = -1;
            if (animator != null)
            {
                // Cardbox_Destroy.anim is 0.5s; keep its frames in step with the box shape.
                animator.enabled = true;
                animator.speed = 0.5f / duration;
                animator.ResetTrigger("Destroy");
                animator.SetTrigger("Destroy");
            }

            return true;
        }

        void Update()
        {
            if (!playing) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int frame = Mathf.Min(FrameHeights.Length - 1, Mathf.FloorToInt(t * FrameHeights.Length));
            if (frame != lastFrame)
            {
                lastFrame = frame;
                if (!instantNonSolid)
                {
                    body?.ResizeShape(new Vector2(fullSize.x, fullSize.y * FrameHeights[frame]));
                    geometry?.Rebuild();
                }
            }

            if (t >= 1f) Finish();
        }

        void Finish()
        {
            playing = false;
            finished = true;
            body?.ResizeShape(new Vector2(fullSize.x, fullSize.y * FrameHeights[FrameHeights.Length - 1]));
            body?.SetSolid(false);
            if (animator != null) animator.enabled = false;
            // The flattened box stays visible, in the placement list and grabbable by the player.
            geometry?.Rebuild();
        }

        /// <summary>Called when the item is committed again: it is a full, solid cardbox once more.</summary>
        public void Restore()
        {
            if (!finished && !playing) return;

            playing = false;
            finished = false;
            instantNonSolid = false;
            elapsed = 0f;
            lastFrame = -1;
            body?.SetSolid(true);
            body?.ResetShape();
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.sprite = originalSprite;
            }
            if (animator != null)
            {
                animator.enabled = true;
                animator.ResetTrigger("Destroy");
                animator.Play(0, 0, 0f);
            }
            geometry?.Rebuild();
        }
    }
}
