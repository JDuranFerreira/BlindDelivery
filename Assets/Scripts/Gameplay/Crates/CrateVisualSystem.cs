using System.Collections.Generic;
using BlindDelivery.Core.Audio;
using BlindDelivery.Gameplay.Movement;
using UnityEngine;

namespace BlindDelivery.Gameplay.Crates
{
    /// <summary>
    /// Presents a crate loss (GDD §3): the courier flashes three times and the top carried box
    /// falls through the map until it disappears. No crate is instantiated and nothing lands —
    /// the count lives in Core and this is only its presentation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrateVisualSystem : MonoBehaviour
    {
        [SerializeField] SimulationRunner runner;
        [SerializeField] RectLevelGeometry geometry;
        [SerializeField] CarriedCrateStack carriedStack;
        [SerializeField] DeliverymanView deliverymanView;
        [SerializeField, Min(0f)] float gravity = 9.81f;
        [SerializeField, Min(0f)] float fallOutMargin = 1f;
        [SerializeField, Min(0f)] float flashHalfPeriodSeconds = 0.1f;
        [SerializeField, Min(1)] int crateLossFlashes = 3;

        readonly List<DroppedCrate> falling = new List<DroppedCrate>();

        IAudioService audio;

        public IReadOnlyList<DroppedCrate> Falling => falling;

        void OnEnable() => BindLevel();

        /// <summary>Re-resolve level-owned collaborators after the host swaps the level instance.</summary>
        public void BindLevel()
        {
            // Detached boxes live in the host scene, not the level prefab — clear any left over
            // from the previous run before the new level is bound.
            foreach (DroppedCrate drop in falling)
            {
                if (drop == null) continue;
                if (Application.isPlaying) Destroy(drop.gameObject);
                else DestroyImmediate(drop.gameObject);
            }
            falling.Clear();

            if (runner != null) runner.CrateLost -= OnCrateLost;
            if (runner == null) runner = FindAnyObjectByType<SimulationRunner>();
            if (geometry == null) geometry = FindAnyObjectByType<RectLevelGeometry>();
            if (carriedStack == null) carriedStack = FindAnyObjectByType<CarriedCrateStack>();
            if (deliverymanView == null) deliverymanView = FindAnyObjectByType<DeliverymanView>();
            if (BlindDelivery.Gameplay.AppBootstrap.Instance != null &&
                BlindDelivery.Gameplay.AppBootstrap.Instance.Services != null)
            {
                BlindDelivery.Gameplay.AppBootstrap.Instance.Services.TryGet<IAudioService>(out audio);
            }
            if (runner != null) runner.CrateLost += OnCrateLost;
        }

        void OnDisable()
        {
            if (runner != null) runner.CrateLost -= OnCrateLost;
        }

        void OnCrateLost(Vector2 _)
        {
            deliverymanView?.PlayCrateLossFlash(crateLossFlashes, flashHalfPeriodSeconds);

            GameObject box = carriedStack != null ? carriedStack.DetachTopBox() : null;
            if (box == null) return;

            audio?.PlaySfx(AudioCueKeys.CrateDrop, 0.6f);
            DroppedCrate drop = box.AddComponent<DroppedCrate>();
            drop.Initialize(gravity, geometry != null ? geometry.LevelBounds.min.y : -1000f, fallOutMargin);
            falling.Add(drop);
        }

        void Update()
        {
            // Presentation only: boxes keep falling after the run ends, so this is not driven by
            // SimulationRunner.Stepped, which stops at the result screen.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.1f);
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                if (falling[i] == null)
                {
                    falling.RemoveAt(i);
                    continue;
                }

                if (falling[i].Step(deltaTime))
                {
                    Destroy(falling[i].gameObject);
                    falling.RemoveAt(i);
                }
            }
        }
    }
}
