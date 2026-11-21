using System;

namespace BlindDelivery.Core.Upgrades
{
    /// <summary>One upgrade's tunable tiers. Costs and star gates are indexed by next level.</summary>
    public sealed class UpgradeDefinition
    {
        public UpgradeDefinition(UpgradeKind kind, string name, int[] creditCosts, int[] starGates)
        {
            Kind = kind;
            Name = name;
            CreditCosts = creditCosts;
            StarGates = starGates;
        }

        public UpgradeKind Kind { get; }
        public string Name { get; }
        public int[] CreditCosts { get; }
        public int[] StarGates { get; }
        public int MaxLevel => CreditCosts.Length;
    }

    /// <summary>
    /// The GDD §7 shop table as data. Star thresholds were left open in the design doc; these are
    /// starting values, kept here so a tuning pass changes one table and not the purchase rules.
    /// </summary>
    public static class UpgradeCatalog
    {
        // Indexed by (int)UpgradeKind — keep this order aligned with the enum.
        public static readonly UpgradeDefinition[] All =
        {
            new UpgradeDefinition(UpgradeKind.EcholocationSlowdown, "Echo Slow-Down",
                new[] { 200, 600, 1800 }, new[] { 3, 10, 24 }),
            new UpgradeDefinition(UpgradeKind.HapticSensitivity, "Haptic Sensitivity",
                new[] { 100, 300, 900 }, new[] { 3, 10, 24 }),
            new UpgradeDefinition(UpgradeKind.BoxCapacity, "Box Capacity",
                new[] { 500, 1500 }, new[] { 6, 20 }),
            new UpgradeDefinition(UpgradeKind.ItemsOnMap, "Items on Map",
                new[] { 100, 250, 500, 1000, 2000 }, new[] { 0, 5, 12, 24, 40 }),
            new UpgradeDefinition(UpgradeKind.EcholocationRange, "Echo Range",
                new[] { 150, 400, 800, 1600 }, new[] { 0, 8, 18, 30 }),
            new UpgradeDefinition(UpgradeKind.EcholocationRefreshRate, "Echo Refresh",
                new[] { 150, 400, 800, 1600 }, new[] { 0, 8, 18, 30 }),
            new UpgradeDefinition(UpgradeKind.PrepTime, "Prep Time",
                new[] { 200, 600, 1800 }, new[] { 3, 10, 24 }),
            new UpgradeDefinition(UpgradeKind.BeaconDuration, "Beacon Duration",
                new[] { 100, 300, 900 }, new[] { 5, 14, 30 }),
            new UpgradeDefinition(UpgradeKind.CargoInsurance, "Cargo Insurance",
                new[] { 300, 900, 2700 }, new[] { 8, 20, 40 }),
        };

        /// <summary>Credits for a level's first completion. Replays grant nothing.</summary>
        public const int CreditsPerLevel = 100;

        public static UpgradeDefinition Get(UpgradeKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < All.Length ? All[index] : null;
        }
    }
}
