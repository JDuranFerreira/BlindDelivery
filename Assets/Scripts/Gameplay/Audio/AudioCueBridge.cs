using System.Collections.Generic;
using BlindDelivery.Core.Audio;
using BlindDelivery.Core.Movement;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Sensory;
using UnityEngine;

namespace BlindDelivery.Gameplay.Audio
{
    /// <summary>
    /// Plays the audible layer that the blind mechanics depend on: footsteps paced by walking
    /// speed and crate load, crate/delivery events, item placement and the rising ledge warning.
    /// It only asks AudioHost for stable cue keys — which clip implements each cue is data
    /// (AudioLibrary), so placeholder clips can be replaced without touching gameplay.
    /// </summary>
    public sealed class AudioCueBridge : MonoBehaviour
    {
        const float EdgeWarningThreshold = 0.55f;
        const float EdgeWarningCooldown = 1.5f;

        IAudioService audio;
        SimulationRunner runner;
        SensorySystem sensory;
        ItemPlacementController items;
        float stepClock;
        float edgeCooldown;
        readonly HashSet<int> seenItems = new HashSet<int>();

        void OnEnable()
        {
            if (AppBootstrap.Instance != null && AppBootstrap.Instance.Services != null &&
                AppBootstrap.Instance.Services.TryGet<IAudioService>(out IAudioService found))
            {
                audio = found;
            }

            runner = FindAnyObjectByType<SimulationRunner>();
            sensory = FindAnyObjectByType<SensorySystem>();
            items = FindAnyObjectByType<ItemPlacementController>();
            if (runner != null)
            {
                runner.CrateLost += OnCrateLost;
                runner.RunDelivered += OnDelivered;
                runner.RunFailed += OnFailed;
                runner.Stepped += OnStepped;
            }
        }

        void OnDisable()
        {
            if (runner == null) return;
            runner.CrateLost -= OnCrateLost;
            runner.RunDelivered -= OnDelivered;
            runner.RunFailed -= OnFailed;
            runner.Stepped -= OnStepped;
        }

        void OnCrateLost(Vector2 at) => audio?.PlaySfx(AudioCueKeys.CrateLost, 1f);

        void OnDelivered() => audio?.PlaySfx(AudioCueKeys.CrateDelivered, 1f);

        void OnFailed() => audio?.PlaySfx(AudioCueKeys.CrateLost, 1f);

        void OnStepped(float deltaTime)
        {
            if (audio == null) return;

            edgeCooldown -= deltaTime;
            if (sensory != null && edgeCooldown <= 0f &&
                sensory.LastReading.WarningIntensity > EdgeWarningThreshold)
            {
                audio.PlaySfx(AudioCueKeys.EdgeWarning, Mathf.Clamp01(sensory.LastReading.WarningIntensity));
                edgeCooldown = EdgeWarningCooldown;
            }

            PlayNewItemCues();
            if (runner == null) return;

            MovementState state = runner.Machine != null ? runner.Machine.State : MovementState.Idle;
            if (state != MovementState.Walking && state != MovementState.Slowed)
            {
                stepClock = 0f;
                return;
            }

            float speed = Mathf.Max(0.5f, runner.LevelSpeed);
            stepClock += deltaTime;
            if (stepClock < 0.42f / speed) return;
            stepClock = 0f;

            string speedBand = speed < 2f ? "slow" : (speed < 2.8f ? "normal" : "fast");
            string weight = runner.Crates != null && runner.Crates.Count > 0 ? "loaded" : "light";
            // Current levels use one surface; the library already carries the other three for
            // authored worlds that tag a surface type.
            audio.PlaySfx(AudioCueKeys.Footstep("stone", speedBand, weight), 0.6f);
        }

        void PlayNewItemCues()
        {
            if (items == null) return;
            IReadOnlyList<GuidanceItem> placed = items.PlacedItems;
            for (int i = 0; i < placed.Count; i++)
            {
                GuidanceItem item = placed[i];
                if (item != null && seenItems.Add(item.InstanceId))
                {
                    audio.PlaySfx(AudioCueKeys.Place(item.Type), 0.9f);
                }
            }
        }
    }
}
