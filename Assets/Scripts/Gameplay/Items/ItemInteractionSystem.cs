using System.Collections.Generic;
using BlindDelivery.Core.Audio;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using BlindDelivery.Core.Movement;
using BlindDelivery.Gameplay.Balance;
using BlindDelivery.Gameplay.Movement;
using UnityEngine;

namespace BlindDelivery.Gameplay.Items
{
    /// <summary>
    /// Deterministic overlap checks between the deliveryman and placed items. Runs from the
    /// fixed-step simulation before the state machine ticks, so a jumppad launch owns the
    /// character's velocity for the whole arc; a cardbox landing is reported when a fall ends.
    /// No physics contact events or legacy 2D APIs are involved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ItemInteractionSystem : MonoBehaviour
    {
        const float SpringImpulseCooldown = 0.3f;

        [SerializeField] ItemPlacementController items;
        [SerializeField] CoreMotor deliveryman;
        [SerializeField, Min(0.1f)] float halfHeight = 0.5f;
        [SerializeField, Min(0f)] float horizontalReach = 0.6f;
        [SerializeField, Min(0f)] float centerReach = 0.2f;
        [SerializeField, Min(0f)] float topBand = 0.25f;
        [SerializeField, Min(0f)] float sideBand = 0.25f;

        GameBalance balance;
        SimulationRunner runner;
        IAudioService audio;
        int latchedPadId = -1;
        float springCooldown;
        readonly HashSet<int> latchedSpeed = new HashSet<int>();
        readonly HashSet<int> latchedHazard = new HashSet<int>();
        readonly HashSet<int> latchedWind = new HashSet<int>();

        /// <summary>Clears per-run latches when a host swaps levels without reloading the scene.</summary>
        public void ResetForValidation()
        {
            latchedSpeed.Clear();
            latchedHazard.Clear();
            latchedWind.Clear();
            latchedPadId = -1;
            springCooldown = 0f;
        }

        /// <summary>Re-attach to the replacement runner and courier after a level swap.</summary>
        public void BindLevel()
        {
            ResetForValidation();
            SimulationRunner current = FindAnyObjectByType<SimulationRunner>();
            GameBalanceAsset balanceAsset = FindAnyObjectByType<GameBalanceAsset>();
            Initialize(balanceAsset != null ? balanceAsset.ToGameBalance() : new GameBalance(), current);
        }

        public void Initialize(GameBalance data, SimulationRunner simulationRunner)
        {
            balance = data;
            runner = simulationRunner;
            if (BlindDelivery.Gameplay.AppBootstrap.Instance != null)
            {
                BlindDelivery.Gameplay.AppBootstrap.Instance.Services.TryGet<IAudioService>(out audio);
            }
            // Resolve scene collaborators once, at the composition root, not on every step.
            if (items == null) items = FindAnyObjectByType<ItemPlacementController>();
            if (deliveryman == null) deliveryman = FindAnyObjectByType<CoreMotor>();
        }

        /// <summary>Called by SimulationRunner each fixed step, before the walking controller ticks.</summary>
        public void BeforeTick(float deltaTime, float x, float y)
        {
            if (balance == null || items == null || deliveryman == null || runner == null || runner.Machine == null)
            {
                return;
            }

            springCooldown = Mathf.Max(0f, springCooldown - deltaTime);
            foreach (GuidanceItem item in items.PlacedItems)
            {
                if (!item.IsPlaced || !item.IsSettled) continue;
                int id = item.InstanceId;
                Bounds pad = InteractionBounds(item);

                // A cardbox walked into from the side collapses before the movement probe runs,
                // so WallAhead never turns the courier around. Top landings keep cushioning.
                if (item.Type == ItemType.Cardbox)
                {
                    bool onTop = ItemInteractionRules.TouchesTop(
                        Footprint(pad), x, y - halfHeight, horizontalReach, topBand);
                    bool walking = runner.Machine.State == MovementState.Walking ||
                                   runner.Machine.State == MovementState.Slowed;
                    if (walking && !onTop && ItemInteractionRules.TouchesSide(
                            Footprint(pad), x, y, horizontalReach, sideBand))
                    {
                        if (item.GetComponent<CardboxDestroyEffect>()?.CollapseFromSide() == true)
                            audio?.PlaySfx(AudioCueKeys.CardboxBreak, 0.8f);
                    }
                }

                if (item.Type == ItemType.JumpPad)
                {
                    bool onPad = ItemInteractionRules.ReachedSpringCenter(
                        Footprint(pad), x, y - halfHeight, centerReach, topBand);
                    if (id == latchedPadId)
                    {
                        if (!onPad) latchedPadId = -1;
                        continue;
                    }
                    if (!onPad || springCooldown > 0f) continue;

                    float vertical = ItemInteractionRules.LaunchVerticalSpeed(balance);
                    float horizontal = ItemInteractionRules.LaunchHorizontalSpeed(balance, runner.Machine.Facing, runner.LevelSpeed);
                    runner.Machine.Launch(horizontal, vertical);
                    audio?.PlaySfx(AudioCueKeys.LaunchJumpPad, 0.9f);
                    latchedPadId = id;
                    springCooldown = SpringImpulseCooldown;
                    continue;
                }

                bool touching = ItemInteractionRules.TouchesTop(
                    Footprint(pad), x, y - halfHeight, horizontalReach, topBand);
                // Level hazards are triggers the courier walks through, not objects he lands on.
                // A top-only probe misses them at body height, which is exactly where they sit.
                bool levelHazard = item.Type == ItemType.Spikes || item.Type == ItemType.FallingObject;
                bool bodyTouching = levelHazard && ItemInteractionRules.OverlapsBody(
                    Footprint(pad), x, y, halfHeight, horizontalReach);
                if (!touching && !bodyTouching)
                {
                    latchedSpeed.Remove(id);
                    latchedHazard.Remove(id);
                    latchedWind.Remove(id);
                    // Keep checking later items: one item being out of reach says nothing
                    // about the ones after it in the placed-items list.
                    continue;
                }

                switch (item.Type)
                {
                    case ItemType.BubbleGum:
                        if (!latchedSpeed.Add(id)) break;
                        runner.Machine.ApplySpeed(
                            ItemInteractionRules.SpeedFactor(balance, item.Type),
                            balance.BubbleGumDurationSeconds);
                        audio?.PlaySfx(AudioCueKeys.SpeedSlow, 0.7f);
                        break;

                    case ItemType.Oil:
                        if (!latchedSpeed.Add(id)) break;
                        runner.Machine.ApplySpeed(
                            ItemInteractionRules.SpeedFactor(balance, item.Type),
                            balance.OilDurationSeconds);
                        audio?.PlaySfx(AudioCueKeys.SpeedFast, 0.7f);
                        break;

                    case ItemType.Spikes:
                        if (bodyTouching && latchedHazard.Add(id))
                        {
                            audio?.PlaySfx(AudioCueKeys.HazardHit, 1f);
                            runner.FailRun();
                        }
                        break;

                    case ItemType.FallingObject:
                        if (bodyTouching && latchedHazard.Add(id))
                        {
                            audio?.PlaySfx(AudioCueKeys.HazardCrate, 1f);
                            runner.LoseCrateFromHazard();
                        }
                        break;

                    case ItemType.WindBreak:
                        if (latchedWind.Add(id))
                        {
                            runner.Machine.Launch(0f,
                                ItemInteractionRules.WindLaunchVerticalSpeed(balance));
                            audio?.PlaySfx(AudioCueKeys.LaunchWind, 0.9f);
                        }
                        break;

                    case ItemType.AudioBeacon:
                        if (latchedHazard.Add(id)) audio?.PlaySfx(AudioCueKeys.BeaconPing, 1f);
                        break;
                }
            }

            // A cardbox is consumed when the deliveryman reaches its top. This runs on the
            // fixed step regardless of whether the fall was long enough to lose a crate.
            if (IsCushionedLanding(out GuidanceItem cushion))
            {
                if (cushion.GetComponent<CardboxDestroyEffect>()?.Play() == true)
                    audio?.PlaySfx(AudioCueKeys.CushionLand, 0.9f);
            }
        }

        /// <summary>
        /// Interactions use the thin physics shape, not the sprite bounds: a pad's art includes
        /// transparent space above the trigger, which would fire the spring while the courier is
        /// still well above the image.
        /// </summary>
        static Bounds InteractionBounds(GuidanceItem item)
            => item.Body != null ? item.Body.WorldShapeBounds : item.WorldBounds;

        static InteractionFootprint Footprint(Bounds bounds)
            => new InteractionFootprint(
                bounds.center.x, bounds.extents.x, bounds.min.y, bounds.max.y);

        /// <summary>True when the deliveryman came down on a cardbox, so the drop costs no crate.</summary>
        public bool IsCushionedLanding() => IsCushionedLanding(out _);

        /// <summary>Also returns the cardbox that absorbed the landing, so it can play its destroy effect.</summary>
        public bool IsCushionedLanding(out GuidanceItem cushion)
        {
            cushion = null;
            if (items == null || deliveryman == null) return false;

            deliveryman.ReadPosition(out float x, out float y);
            foreach (GuidanceItem item in items.PlacedItems)
            {
                if (item.IsPlaced && item.IsSettled && item.Type == ItemType.Cardbox)
                {
                    Bounds box = InteractionBounds(item);
                    if (ItemInteractionRules.TouchesTop(
                            Footprint(box), x, y - halfHeight, horizontalReach, topBand))
                    {
                        cushion = item;
                        return true;
                    }
                }
            }

            return false;
        }

    }
}
