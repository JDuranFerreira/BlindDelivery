using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Progress;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Upgrades;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Phase 8 rules: stars gate, credits spend, and one payout per level.</summary>
    public class ProgressRulesTests
    {
        static LevelResultsData Results(params (string id, int stars)[] entries)
        {
            var data = new LevelResultsData();
            foreach (var e in entries) data.levels.Add(new LevelResultEntry { levelId = e.id, bestStars = e.stars });
            return data;
        }

        [Test]
        public void TotalStars_SumsBestResultsOnly()
        {
            LevelResultsData data = Results(("A", 3), ("B", 1), ("C", -1));
            data.levels.Add(null);

            Assert.That(ProgressRules.TotalStars(data), Is.EqualTo(4));
            Assert.That(ProgressRules.TotalStars(null), Is.Zero);
        }

        [Test]
        public void ReplayingALevel_NeverDoubleCountsStars()
        {
            LevelResultsData data = Results(("A", 2));
            data.Record("A", 12f, 3);
            data.Record("A", 9f, 1); // better time, worse stars

            Assert.That(data.levels, Has.Count.EqualTo(1));
            Assert.That(data.levels[0].bestStars, Is.EqualTo(3));
            Assert.That(ProgressRules.TotalStars(data), Is.EqualTo(3));
        }

        [Test]
        public void Catalog_CoversEveryUpgradeWithAlignedTiers()
        {
            foreach (UpgradeKind kind in System.Enum.GetValues(typeof(UpgradeKind)))
            {
                UpgradeDefinition definition = UpgradeCatalog.Get(kind);
                Assert.That(definition, Is.Not.Null, kind.ToString());
                Assert.That(definition.Kind, Is.EqualTo(kind), "catalog index must match the enum value");
                Assert.That(definition.CreditCosts.Length, Is.EqualTo(definition.StarGates.Length), kind.ToString());
                Assert.That(definition.MaxLevel, Is.GreaterThan(0), kind.ToString());
            }
        }

        [Test]
        public void Purchase_RequiresStarsThenCredits_AndNeverSpendsStars()
        {
            var progress = new ProgressData { credits = 1000 };

            // Echo Slow-Down tier 1: 3 stars, 200 credits.
            Assert.That(ProgressRules.CanPurchase(progress, 0, UpgradeKind.EcholocationSlowdown),
                Is.EqualTo(PurchaseBlock.NotEnoughStars));
            Assert.That(ProgressRules.CanPurchase(progress, 3, UpgradeKind.EcholocationSlowdown),
                Is.EqualTo(PurchaseBlock.None));

            progress.credits = 100;
            Assert.That(ProgressRules.CanPurchase(progress, 3, UpgradeKind.EcholocationSlowdown),
                Is.EqualTo(PurchaseBlock.NotEnoughCredits));
            Assert.That(ProgressRules.Purchase(progress, 3, UpgradeKind.EcholocationSlowdown), Is.False);
            Assert.That(progress.credits, Is.EqualTo(100));

            progress.credits = 1000;
            Assert.That(ProgressRules.Purchase(progress, 3, UpgradeKind.EcholocationSlowdown), Is.True);
            Assert.That(progress.credits, Is.EqualTo(800));
            Assert.That(progress.upgradeLevels[(int)UpgradeKind.EcholocationSlowdown], Is.EqualTo(1));
        }

        [Test]
        public void MaxedUpgrade_CannotBeBoughtAgain()
        {
            var progress = new ProgressData { credits = 99999 };
            UpgradeDefinition definition = UpgradeCatalog.Get(UpgradeKind.BoxCapacity);
            progress.upgradeLevels[(int)UpgradeKind.BoxCapacity] = definition.MaxLevel;

            Assert.That(ProgressRules.CanPurchase(progress, 999, UpgradeKind.BoxCapacity),
                Is.EqualTo(PurchaseBlock.Maxed));
            Assert.That(ProgressRules.Purchase(progress, 999, UpgradeKind.BoxCapacity), Is.False);
            Assert.That(progress.credits, Is.EqualTo(99999));
        }

        [Test]
        public void CompletionCredits_PayOncePerLevel()
        {
            var progress = new ProgressData();

            Assert.That(ProgressRules.CompletionCredits(progress, "Level01", 100), Is.EqualTo(100));
            Assert.That(ProgressRules.CompletionCredits(progress, "Level01", 100), Is.Zero);
            Assert.That(ProgressRules.CompletionCredits(progress, "Level02", 100), Is.EqualTo(100));
            Assert.That(ProgressRules.CompletionCredits(progress, "", 100), Is.Zero);
            Assert.That(progress.credits, Is.EqualTo(200));
            Assert.That(ProgressRules.IsCompleted(progress, "Level01"), Is.True);
        }

        [Test]
        public void OldProgressSave_IsRepairedToCurrentUpgradeCount()
        {
            var progress = new ProgressData { upgradeLevels = new[] { 1, 2 }, completedLevels = null };

            progress.EnsureShape();

            Assert.That(progress.upgradeLevels.Length, Is.EqualTo(9));
            Assert.That(progress.upgradeLevels[0], Is.EqualTo(1));
            Assert.That(progress.upgradeLevels[1], Is.EqualTo(2));
            Assert.That(progress.completedLevels, Is.Not.Null);
        }

        [Test]
        public void ToolExtras_MigratesOldSaveWithoutChangingExistingValues()
        {
            var progress = new ProgressData { itemExtras = new[] { 2, 1 } };

            progress.EnsureShape();

            Assert.That(progress.itemExtras.Length, Is.EqualTo(ProgressData.ToolTypeCount));
            Assert.That(progress.itemExtras[0], Is.EqualTo(2));
            Assert.That(progress.itemExtras[1], Is.EqualTo(1));
        }

        [Test]
        public void NormalizeToolExtras_SpendsExactlyTheOwnedTiers()
        {
            var extras = new Dictionary<ItemType, int>
            {
                [ItemType.Crate] = 2,
                [ItemType.JumpPad] = 1,
            };

            int[] saved = ProgressRules.NormalizeToolExtras(3, extras);

            Assert.That(saved, Is.Not.Null);
            Assert.That(saved[(int)ItemType.Crate], Is.EqualTo(2));
            Assert.That(saved[(int)ItemType.JumpPad], Is.EqualTo(1));
            Assert.That(ProgressRules.NormalizeToolExtras(2, extras), Is.Null);
            Assert.That(ProgressRules.NormalizeToolExtras(3, null), Is.Null);
        }
    }
}
