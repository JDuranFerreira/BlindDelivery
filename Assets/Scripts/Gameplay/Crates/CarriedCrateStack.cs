using System.Collections.Generic;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Physics;
using UnityEngine;

namespace BlindDelivery.Gameplay.Crates
{
    /// <summary>
    /// Visual stack of the crates the courier is carrying. Boxes live under a fixed anchor on the
    /// deliveryman, one directly above the previous one, so they move with him and never need
    /// physics bodies. The count comes from Core's CrateStack; this class only renders it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriedCrateStack : MonoBehaviour
    {
        [SerializeField] Transform anchor;
        [SerializeField] GameObject boxPrefab;
        [SerializeField, Min(0.01f)] float boxHeight = 0.5f;
        [SerializeField] int sortingOrder = 2;

        readonly List<GameObject> boxes = new List<GameObject>();
        SimulationRunner runner;

        public int BoxCount => boxes.Count;

        /// <summary>Editor/test wiring for the fixed point and the box prefab.</summary>
        public void Configure(Transform stackAnchor, GameObject prefab, float height = 0.5f)
        {
            anchor = stackAnchor;
            boxPrefab = prefab;
            boxHeight = Mathf.Max(0.01f, height);
        }

        void Awake()
        {
            runner = FindAnyObjectByType<SimulationRunner>();
            SyncTo(CurrentCount);
        }

        void Update()
        {
            if (runner == null) runner = FindAnyObjectByType<SimulationRunner>();
            SyncTo(CurrentCount);
        }

        int CurrentCount => runner != null && runner.Crates != null ? runner.Crates.Count : 0;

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
                if (renderer != null) renderer.sortingOrder = sortingOrder;
                boxes.Add(box);
            }
        }
    }
}
