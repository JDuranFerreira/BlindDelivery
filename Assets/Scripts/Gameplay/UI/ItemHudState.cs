using System;
using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Run;
using BlindDelivery.Core.UI;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Sensory;
using UnityEngine;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Adapter from the live gameplay objects to the HUD's narrow data contract. Keeping this
    /// translation here lets the view stay independent of placement and simulation classes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ItemHudState : MonoBehaviour, IItemHudState, ISceneServiceConsumer
    {
        [SerializeField] ItemPlacementController items;
        [SerializeField] SensorySystem sensory;

        RunContextProvider runs;

        static readonly IReadOnlyList<ItemType> NoTools = Array.Empty<ItemType>();

        void Awake() => BindLevel();

        public void Configure(SceneServiceBundle services)
        {
            runs = services.Runs;
        }

        /// <summary>Re-resolve the placement controller after a level swap in the host scene.</summary>
        public void BindLevel()
        {
            if (items == null) items = FindAnyObjectByType<ItemPlacementController>();
            if (sensory == null) sensory = FindAnyObjectByType<SensorySystem>();
        }

        /// <summary>
        /// Only the player tools this level grants. The placement controller builds its factory
        /// from those definitions, so level fixtures (wind, etc.) never reach the HUD.
        /// </summary>
        public IReadOnlyList<ItemType> Tools => items != null ? items.SupportedTypes : NoTools;

        // Availability comes from the factory, so adding a tool never edits this adapter.
        public bool IsToolAvailable(ItemType type) => items != null && items.IsToolSupported(type);

        public int RemainingFor(ItemType type) => items != null ? items.RemainingFor(type) : 0;

        public float ToolCooldownRatio => SelectedTool.HasValue ? CooldownRatioFor(SelectedTool.Value) : 0f;

        public float CooldownRatioFor(ItemType type)
        {
            if (items == null || items.Cooldowns == null) return 0f;
            float duration = items.CooldownSeconds(type);
            if (duration <= 0f) return 0f;

            float remaining = 0f;
            foreach (GuidanceItem item in items.PlacedItems)
            {
                if (item.Type == type) remaining = Mathf.Max(remaining, items.Cooldowns.Remaining(item.InstanceId));
            }

            return Mathf.Clamp01(remaining / duration);
        }

        public int Crates => runs != null ? runs.Snapshot.CrateCount : 0;

        public int Points => items != null && items.Budget != null ? items.Budget.Points : 0;

        public int MaxPoints => items != null && items.Budget != null ? items.Budget.StartingPoints : 0;

        public bool IsPreparing => runs != null && runs.Snapshot.IsPreparing;

        public float PrepRemainingSeconds => runs != null ? runs.Snapshot.PrepRemaining : 0f;

        public float SensoryRefreshSeconds => sensory != null ? sensory.RefreshSeconds : 0f;

        public ItemType? SelectedTool => items != null ? items.SelectedType : null;

        public float ToolCooldownSeconds
        {
            get
            {
                if (items == null || !items.SelectedType.HasValue) return 0f;

                float remaining = 0f;
                foreach (GuidanceItem item in items.PlacedItems)
                {
                    if (item.Type == items.SelectedType.Value)
                    {
                        remaining = Mathf.Max(remaining, items.Cooldowns.Remaining(item.InstanceId));
                    }
                }

                return remaining;
            }
        }

        public void SelectTool(int index)
        {
            IReadOnlyList<ItemType> tools = Tools;
            if (index < 0 || index >= tools.Count) return;
            if (IsToolAvailable(tools[index])) items.SelectType(tools[index]);
        }
    }
}
