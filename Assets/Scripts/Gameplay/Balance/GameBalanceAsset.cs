using System;
using System.Collections.Generic;
using UnityEngine;
using BlindDelivery.Core.Balance;

namespace BlindDelivery.Gameplay.Balance
{
    /// <summary>
    /// Unity Inspector wrapper for <see cref="GameBalance"/>. One asset instance holds the
    /// game-wide tuning values. Core logic reads the pure C# <see cref="GameBalance"/> data,
    /// while this ScriptableObject exposes it to designers and to runtime bootstrap.
    ///
    /// Create one via the context menu: Assets &gt; Create &gt; Blind Delivery &gt; Game Balance.
    /// </summary>
    [CreateAssetMenu(menuName = "Blind Delivery/Game Balance", fileName = "GameBalance")]
    public sealed class GameBalanceAsset : ScriptableObject
    {
        [Header("Fall rules")]
        [Tooltip("Maximum fall distance in cells before the top crate is lost.")]
        [SerializeField] int safeFallHeightCells = 3;

        [Header("Simulation")]
        [Tooltip("Fixed simulation step in seconds (0.02s = 50 steps per second).")]
        [SerializeField] float fixedStepSeconds = 0.02f;
        [Tooltip("Forward walking speed in metres per second (GDD range 1.5–3.5).")]
        [SerializeField] float deliverymanSpeed = 2.5f;
        [Tooltip("Gravity magnitude; the jumppad impulse is derived from this and the launch height.")]
        [SerializeField] float gravity = 9.81f;
        [Tooltip("Jumppad launch height in level cells.")]
        [SerializeField] float jumppadLaunchHeightCells = 5f;
        [Tooltip("Jumppad forward speed as a fraction of walking speed.")]
        [SerializeField] float jumppadForwardSpeedFactor = 0.5f;

        [Header("Speed objects")]
        [SerializeField] float bubbleGumSpeedFactor = 0.5f;
        [SerializeField] float oilSpeedFactor = 1.5f;
        [SerializeField] float bubbleGumDurationSeconds = 1f;
        [SerializeField] float oilDurationSeconds = 1f;
        [SerializeField] float speedEffectSeconds = 1f;

        [Header("Crates")]
        [Tooltip("Base number of crates the deliveryman starts each run with.")]
        [SerializeField] int baseCrateCount = 3;
        [Tooltip("Maximum number of crates the deliveryman can carry (Box Capacity raises to this).")]
        [SerializeField] int maxCrateCount = 5;

        [Header("Items")]
        [SerializeField] ItemTuning[] items =
        {
            new ItemTuning { type = ItemType.Ramp, cooldownSeconds = 1f },
            new ItemTuning { type = ItemType.JumpPad, cooldownSeconds = 2f },
            new ItemTuning { type = ItemType.BubbleGum, cooldownSeconds = 0.5f },
            new ItemTuning { type = ItemType.AudioBeacon, cooldownSeconds = 3f },
            new ItemTuning { type = ItemType.WindBreak, cooldownSeconds = 1f },
            new ItemTuning { type = ItemType.Cardbox, cooldownSeconds = 2f },
            new ItemTuning { type = ItemType.Bridge, cooldownSeconds = 1f },
            new ItemTuning { type = ItemType.Crate, cooldownSeconds = 0.5f },
            new ItemTuning { type = ItemType.Oil, cooldownSeconds = 0.5f },
            new ItemTuning { type = ItemType.Spikes, cooldownSeconds = 0f },
            new ItemTuning { type = ItemType.FallingObject, cooldownSeconds = 0f },
        };

        /// <summary>Builds the pure-C# <see cref="GameBalance"/> from this asset's fields.</summary>
        public GameBalance ToGameBalance()
        {
            var cooldowns = new Dictionary<ItemType, float>();
            foreach (ItemTuning tuning in items)
            {
                cooldowns[tuning.type] = tuning.cooldownSeconds;
            }

            return new GameBalance
            {
                SafeFallHeightCells = safeFallHeightCells,
                FixedStepSeconds = fixedStepSeconds,
                DeliverymanSpeed = deliverymanSpeed,
                Gravity = gravity,
                JumppadLaunchHeightCells = jumppadLaunchHeightCells,
                JumppadForwardSpeedFactor = jumppadForwardSpeedFactor,
                BubbleGumSpeedFactor = bubbleGumSpeedFactor,
                OilSpeedFactor = oilSpeedFactor,
                BubbleGumDurationSeconds = bubbleGumDurationSeconds,
                OilDurationSeconds = oilDurationSeconds,
                SpeedEffectSeconds = speedEffectSeconds,
                BaseCrateCount = baseCrateCount,
                MaxCrateCount = maxCrateCount,
                ItemCooldownSeconds = cooldowns,
            };
        }

        [Serializable]
        public struct ItemTuning
        {
            public ItemType type;
            [Min(0)] public float cooldownSeconds;
        }
    }
}
