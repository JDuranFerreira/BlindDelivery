using System;
using System.Collections.Generic;
using BlindDelivery.Core.Balance;

namespace BlindDelivery.Core.Items
{
    /// <summary>
    /// Pure per-type inventory rules. Every granted tool starts with one instance; the Items on
    /// Map tiers add instances the player assigned before the level started. Gameplay supplies
    /// placed counts as plain integers so this stays UnityEngine-free and EditMode-testable.
    /// </summary>
    public static class ItemInventoryRules
    {
        public const int BaseInstances = 1;

        public static int CapacityFor(ItemType type, IReadOnlyDictionary<ItemType, int> extras)
        {
            int extra = extras != null && extras.TryGetValue(type, out int assigned) ? Math.Max(0, assigned) : 0;
            return BaseInstances + extra;
        }

        public static int RemainingFor(ItemType type, int placedCount, IReadOnlyDictionary<ItemType, int> extras)
            => Math.Max(0, CapacityFor(type, extras) - Math.Max(0, placedCount));

        public static bool CanPlace(ItemType type, int placedCount, IReadOnlyDictionary<ItemType, int> extras)
            => RemainingFor(type, placedCount, extras) > 0;

        /// <summary>
        /// Clamps a saved pre-level assignment to the tools this level grants and to the number of
        /// tiers owned. Unassigned tiers fall onto the first granted tool so the menu always has
        /// a usable default; this makes stale saves harmless when a level's tool set changes.
        /// </summary>
        public static Dictionary<ItemType, int> NormalizeAllocation(
            IReadOnlyList<ItemType> grantedTools,
            int extraCount,
            IReadOnlyDictionary<ItemType, int> saved)
        {
            var result = new Dictionary<ItemType, int>();
            if (grantedTools == null || grantedTools.Count == 0) return result;

            int remaining = Math.Max(0, extraCount);
            foreach (ItemType type in grantedTools)
            {
                if (result.ContainsKey(type)) continue;
                int requested = saved != null && saved.TryGetValue(type, out int value) ? Math.Max(0, value) : 0;
                int assigned = Math.Min(requested, remaining);
                result[type] = assigned;
                remaining -= assigned;
            }

            if (remaining > 0)
            {
                foreach (ItemType type in grantedTools)
                {
                    if (!result.ContainsKey(type)) continue;
                    result[type] += remaining;
                    break;
                }
            }

            return result;
        }
    }
}
