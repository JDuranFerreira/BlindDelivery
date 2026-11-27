using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Pure inventory rules: one instance per granted tool, extras assigned by the player.</summary>
    public sealed class ItemInventoryRulesTests
    {
        static Dictionary<ItemType, int> Extras(params (ItemType type, int count)[] assignments)
        {
            var result = new Dictionary<ItemType, int>();
            foreach ((ItemType type, int count) in assignments) result[type] = count;
            return result;
        }

        [Test]
        public void CapacityFor_NoExtras_IsOne()
        {
            Assert.That(ItemInventoryRules.CapacityFor(ItemType.Crate, null), Is.EqualTo(1));
            Assert.That(ItemInventoryRules.CapacityFor(ItemType.Cardbox, Extras()), Is.EqualTo(1));
        }

        [Test]
        public void CapacityFor_StackedExtras_AddsToBase()
        {
            Assert.That(ItemInventoryRules.CapacityFor(ItemType.Crate, Extras((ItemType.Crate, 3))), Is.EqualTo(4));
            Assert.That(ItemInventoryRules.CapacityFor(ItemType.JumpPad, Extras((ItemType.Crate, 3))), Is.EqualTo(1));
        }

        [Test]
        public void RemainingFor_AtOrOverCapacity_IsNeverNegative()
        {
            IReadOnlyDictionary<ItemType, int> extras = Extras((ItemType.Crate, 1));
            Assert.That(ItemInventoryRules.RemainingFor(ItemType.Crate, 0, extras), Is.EqualTo(2));
            Assert.That(ItemInventoryRules.RemainingFor(ItemType.Crate, 2, extras), Is.Zero);
            Assert.That(ItemInventoryRules.RemainingFor(ItemType.Crate, 5, extras), Is.Zero);
        }

        [Test]
        public void CanPlace_OnlyBelowCapacity()
        {
            IReadOnlyDictionary<ItemType, int> extras = Extras((ItemType.Crate, 1));
            Assert.That(ItemInventoryRules.CanPlace(ItemType.Crate, 1, extras), Is.True);
            Assert.That(ItemInventoryRules.CanPlace(ItemType.Crate, 2, extras), Is.False);
            Assert.That(ItemInventoryRules.CanPlace(ItemType.JumpPad, 1, extras), Is.False);
        }

        [Test]
        public void NormalizeAllocation_DropsUngantedTypesAndCapsTotal()
        {
            var granted = new List<ItemType> { ItemType.Crate, ItemType.JumpPad };
            IReadOnlyDictionary<ItemType, int> saved = Extras(
                (ItemType.Cardbox, 3), (ItemType.Crate, 2), (ItemType.JumpPad, 2));

            Dictionary<ItemType, int> result = ItemInventoryRules.NormalizeAllocation(granted, 3, saved);

            Assert.That(result.ContainsKey(ItemType.Cardbox), Is.False);
            Assert.That(result[ItemType.Crate], Is.EqualTo(2));
            Assert.That(result[ItemType.JumpPad], Is.EqualTo(1));
        }

        [Test]
        public void NormalizeAllocation_NegativeExtras_FallBackToFirstGrantedTool()
        {
            var granted = new List<ItemType> { ItemType.Crate };
            Dictionary<ItemType, int> result = ItemInventoryRules.NormalizeAllocation(
                granted, 1, Extras((ItemType.Crate, -4)));
            Assert.That(result[ItemType.Crate], Is.EqualTo(1));
        }
    }
}
