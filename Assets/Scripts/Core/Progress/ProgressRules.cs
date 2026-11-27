using System;
using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Upgrades;

namespace BlindDelivery.Core.Progress
{
    public enum PurchaseBlock
    {
        None,
        Maxed,
        NotEnoughStars,
        NotEnoughCredits,
    }

    /// <summary>
    /// Pure Phase 8 rules: best results sum into one star total, stars gate (never get spent),
    /// credits are the only currency spent, and each level pays out exactly once.
    /// </summary>
    public static class ProgressRules
    {
        /// <summary>Best stars per level, summed. Replays only ever replace a lower best.</summary>
        public static int TotalStars(LevelResultsData results)
        {
            if (results == null || results.levels == null) return 0;

            int total = 0;
            foreach (LevelResultEntry entry in results.levels)
            {
                if (entry != null && entry.bestStars > 0) total += entry.bestStars;
            }
            return total;
        }

        public static PurchaseBlock CanPurchase(ProgressData progress, int totalStars, UpgradeKind kind)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            progress.EnsureShape();
            UpgradeDefinition definition = UpgradeCatalog.Get(kind);
            if (definition == null) return PurchaseBlock.Maxed;

            int level = progress.upgradeLevels[(int)kind];
            if (level >= definition.MaxLevel) return PurchaseBlock.Maxed;
            if (totalStars < definition.StarGates[level]) return PurchaseBlock.NotEnoughStars;
            if (progress.credits < definition.CreditCosts[level]) return PurchaseBlock.NotEnoughCredits;
            return PurchaseBlock.None;
        }

        /// <summary>Deducts credits and raises the tier. Stars are read but never modified.</summary>
        public static bool Purchase(ProgressData progress, int totalStars, UpgradeKind kind)
        {
            if (CanPurchase(progress, totalStars, kind) != PurchaseBlock.None) return false;

            UpgradeDefinition definition = UpgradeCatalog.Get(kind);
            int index = (int)kind;
            progress.credits -= definition.CreditCosts[progress.upgradeLevels[index]];
            progress.upgradeLevels[index]++;
            return true;
        }

        /// <summary>
        /// Normalizes a saved tool allocation into the enum-indexed save array. Returns null when
        /// the assignment does not spend exactly the owned Items on Map tiers, so a corrupt menu
        /// result can never grant free instances.
        /// </summary>
        public static int[] NormalizeToolExtras(int ownedTiers, IReadOnlyDictionary<ItemType, int> extras)
        {
            if (extras == null || ownedTiers < 0) return null;

            int[] result = new int[ProgressData.ToolTypeCount];
            int total = 0;
            foreach (KeyValuePair<ItemType, int> pair in extras)
            {
                int index = (int)pair.Key;
                if (index < 0 || index >= result.Length || pair.Value < 0) return null;
                result[index] = pair.Value;
                total += pair.Value;
            }

            return total == ownedTiers ? result : null;
        }

        /// <summary>First completion pays; a replay is recognised and silently pays nothing.</summary>
        public static int CompletionCredits(ProgressData progress, string levelId, int credits)
        {
            if (progress == null || string.IsNullOrEmpty(levelId) || credits <= 0) return 0;
            progress.EnsureShape();
            if (progress.completedLevels.Contains(levelId)) return 0;

            progress.completedLevels.Add(levelId);
            progress.credits += credits;
            return credits;
        }

        public static bool IsCompleted(ProgressData progress, string levelId)
            => progress != null && !string.IsNullOrEmpty(levelId) &&
               progress.completedLevels != null && progress.completedLevels.Contains(levelId);
    }
}
