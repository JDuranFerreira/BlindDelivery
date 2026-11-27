using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Progress;

namespace BlindDelivery.Core.Upgrades
{
    /// <summary>
    /// GDD §7 upgrade list. Values 0-2 keep their original serialized meaning; new kinds are
    /// appended so existing save data is not reinterpreted.
    /// </summary>
    public enum UpgradeKind
    {
        EcholocationSlowdown,
        HapticSensitivity,
        BoxCapacity,
        ItemsOnMap,
        EcholocationRange,
        EcholocationRefreshRate,
        PrepTime,
        BeaconDuration,
        CargoInsurance,
    }

    /// <summary>
    /// Minimal ownership gate. Level 0 means not owned; the slow-down checks level 1+ before it
    /// touches the movement state machine. Persistence comes with the progression milestone.
    /// </summary>
    public interface IUpgradeService
    {
        int Level(UpgradeKind kind);

        /// <summary>Extra instances the player assigned to one tool type in the pre-level menu.</summary>
        int ToolExtra(ItemType type);

        /// <summary>Saves a whole assignment; the total must equal the owned Items on Map tiers.</summary>
        Task<bool> SetToolExtrasAsync(IReadOnlyDictionary<ItemType, int> extras);

        bool IsUnlocked(UpgradeKind kind, int level);

        void SetLevel(UpgradeKind kind, int level);

        int Credits { get; }

        int TotalStars { get; }

        /// <summary>Why the next tier cannot be bought right now, or None when it can.</summary>
        PurchaseBlock CanPurchase(UpgradeKind kind);

        /// <summary>Buys the next tier: star gate and credits are checked in one place.</summary>
        Task<bool> TryPurchaseAsync(UpgradeKind kind);

        /// <summary>
        /// Records a completion and grants its credits once per level. Returns the credits granted
        /// (0 on a replay), so callers can show a reward without tracking completion themselves.
        /// </summary>
        Task<int> RecordCompletionAsync(string levelId, int stars, float seconds, int credits);
    }
}
