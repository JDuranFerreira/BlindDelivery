using System.Collections.Generic;
using BlindDelivery.Core.Movement;
using BlindDelivery.Core.Run;
using BlindDelivery.Gameplay.Physics;
using BlindDelivery.Gameplay.UI;
using UnityEngine;

namespace BlindDelivery.Gameplay.Crates
{
    /// <summary>
    /// Visual stack of the crates the courier is carrying. Boxes live under a fixed anchor on the
    /// deliveryman, one directly above the previous one, so they move with him and never need
    /// physics bodies. The count comes from Core's CrateStack; this class only renders it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriedCrateStack : MonoBehaviour, ISceneServiceConsumer
    {
        [SerializeField] Transform anchor;
        [SerializeField] GameObject boxPrefab;
        [SerializeField] Sprite[] boxSprites;
        [SerializeField, Min(0.01f)] float boxHeight = 0.5f;
        [SerializeField] int sortingOrder = 2;

        readonly List<GameObject> boxes = new List<GameObject>();
        RunContextProvider runs;
        IMovementStateProvider facing;
        float anchorHomeX;
        bool anchorHomeCaptured;

        public int BoxCount => boxes.Count;

        public void Configure(SceneServiceBundle services)
        {
            runs = services.Runs;
        }

        /// <summary>Shares the courier's facing source so carried boxes mirror with him.</summary>
        public void ConfigureFacing(IMovementStateProvider provider)
        {
            facing = provider;
        }

        /// <summary>Editor/test wiring for the fixed point and the box prefab.</summary>
        public void Configure(Transform stackAnchor, GameObject prefab, float height = 0.5f,
            Sprite[] sprites = null)
        {
            anchor = stackAnchor;
            boxPrefab = prefab;
            boxSprites = sprites;
            boxHeight = Mathf.Max(0.01f, height);
        }

        /// <summary>
        /// One prefab, different-looking boxes: cycle the authored sprites so the first three
        /// crates are distinct and any extra crates repeat them in order.
        /// </summary>
        public static Sprite SpriteFor(int index, Sprite[] sprites)
            => sprites == null || sprites.Length == 0 ? null : sprites[index % sprites.Length];

        void Awake()
        {
            CaptureAnchorHome();
            SyncTo(CurrentCount);
        }

        void LateUpdate()
        {
            if (facing != null) ApplyFacing(facing.Facing);
        }

        void CaptureAnchorHome()
        {
            if (anchorHomeCaptured || anchor == null) return;
            anchorHomeX = anchor.localPosition.x;
            anchorHomeCaptured = true;
        }

        /// <summary>
        /// Mirrors the carried stack with the courier: both the box sprites and the anchor's
        /// horizontal offset follow the state machine's facing, never the wind or input directly.
        /// </summary>
        public void ApplyFacing(int facingDirection)
        {
            CaptureAnchorHome();
            bool facingLeft = facingDirection < 0;

            if (anchor != null)
            {
                Vector3 position = anchor.localPosition;
                position.x = facingLeft ? -Mathf.Abs(anchorHomeX) : Mathf.Abs(anchorHomeX);
                anchor.localPosition = position;
            }

            foreach (GameObject box in boxes)
            {
                if (box == null) continue;
                SpriteRenderer renderer = box.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.flipX = facingLeft;
            }
        }

        void Update()
        {
            SyncTo(CurrentCount);
        }

        int CurrentCount => runs != null ? runs.Snapshot.CrateCount : 0;

        /// <summary>
        /// Hands the top visual to the caller instead of destroying it. The crate is already
        /// removed from the carried count by Core before this runs, so the box must survive to
        /// animate away. The returned GameObject is parented to the scene with its world pose kept.
        /// </summary>
        public GameObject DetachTopBox()
        {
            if (boxes.Count == 0) return null;

            int last = boxes.Count - 1;
            GameObject box = boxes[last];
            boxes.RemoveAt(last);
            if (box == null) return null;

            box.transform.SetParent(null, true);
            return box;
        }

        /// <summary>Makes the visible stack match the carried count, from the anchor upward.</summary>
        public void SyncTo(int count)
        {
            count = Mathf.Max(0, count);

            while (boxes.Count > count)
            {
                int last = boxes.Count - 1;
                GameObject box = boxes[last];
                boxes.RemoveAt(last);
                if (box == null) continue;
                if (Application.isPlaying) Destroy(box);
                else DestroyImmediate(box);
            }

            while (boxes.Count < count)
            {
                if (anchor == null || boxPrefab == null) return;

                GameObject box = Instantiate(boxPrefab, anchor, false);
                // Carried crates are decoration, never colliders. A designer can accidentally
                // assign a gameplay box prefab; a static body on the courier shoves him into
                // the floor, so strip it here as well as in the authored prefab.
                CoreBody2D body = box.GetComponent<CoreBody2D>();
                if (body != null)
                {
                    if (Application.isPlaying) Destroy(body);
                    else DestroyImmediate(body);
                }

                box.name = "CarriedBox_" + (boxes.Count + 1);
                box.transform.localPosition = new Vector3(0f, boxes.Count * boxHeight, 0f);
                SpriteRenderer renderer = box.GetComponent<SpriteRenderer>();
                Sprite sprite = SpriteFor(boxes.Count, boxSprites);
                if (renderer != null)
                {
                    if (sprite != null) renderer.sprite = sprite;
                    renderer.sortingOrder = sortingOrder;
                    renderer.flipX = facing != null && facing.Facing < 0;
                }
                boxes.Add(box);
            }
        }
    }
}
