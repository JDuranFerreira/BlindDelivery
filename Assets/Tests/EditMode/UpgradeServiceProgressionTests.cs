using System.Threading.Tasks;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Services.Events;
using BlindDelivery.Services.Save;
using BlindDelivery.Services.Upgrades;
using BlindDelivery.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Phase 8: purchases and completion rewards survive a fresh service over the same save.</summary>
    public class UpgradeServiceProgressionTests
    {
        SaveService save;
        InMemorySaveStore store;
        UpgradeService upgrades;

        [SetUp]
        public void SetUp()
        {
            store = new InMemorySaveStore();
            save = new SaveService(store, new EventBus());
            upgrades = new UpgradeService(save);
        }

        static LevelResultsData Results(params (string id, int stars)[] entries)
        {
            var data = new LevelResultsData();
            foreach (var e in entries)
                data.levels.Add(new LevelResultEntry { levelId = e.id, bestStars = e.stars });
            return data;
        }

        [Test]
        public async Task Purchase_IsPersisted_AndDoesNotSpendStars()
        {
            await save.SaveAsync("level_results", Results(("Level01", 3), ("Level02", 1)));
            await upgrades.InitializeAsync();
            await upgrades.RecordCompletionAsync("Level01", 3, 12f, UpgradeCatalog.CreditsPerLevel);
            await upgrades.RecordCompletionAsync("Level02", 1, 15f, UpgradeCatalog.CreditsPerLevel);

            Assert.That(upgrades.TotalStars, Is.EqualTo(4));
            Assert.That(upgrades.Credits, Is.EqualTo(200));

            Assert.That(await upgrades.TryPurchaseAsync(UpgradeKind.EcholocationSlowdown), Is.True);

            Assert.That(upgrades.Level(UpgradeKind.EcholocationSlowdown), Is.EqualTo(1));
            Assert.That(upgrades.Credits, Is.EqualTo(0), "200 credits - the 200-credit first tier");
            Assert.That(upgrades.TotalStars, Is.EqualTo(4), "stars gate, never spent");

            var reloaded = new UpgradeService(save);
            await reloaded.InitializeAsync();
            Assert.That(reloaded.Level(UpgradeKind.EcholocationSlowdown), Is.EqualTo(1));
            Assert.That(reloaded.Credits, Is.Zero);
        }

        [Test]
        public async Task CompletionCredits_ArePaidOnce_AndSurviveReload()
        {
            Assert.That(await upgrades.RecordCompletionAsync("Level01", 3, 12f, 100), Is.EqualTo(100));
            Assert.That(await upgrades.RecordCompletionAsync("Level01", 3, 9f, 100), Is.Zero, "replay pays nothing");
            Assert.That(upgrades.Credits, Is.EqualTo(100));

            var reloaded = new UpgradeService(save);
            await reloaded.InitializeAsync();
            Assert.That(await reloaded.RecordCompletionAsync("Level01", 3, 8f, 100), Is.Zero);
            Assert.That(reloaded.Credits, Is.EqualTo(100));
        }

        [Test]
        public async Task Purchase_WithoutEnoughStars_IsRefusedAndPersistsNothing()
        {
            await save.SaveAsync("level_results", Results(("Level01", 2)));
            await upgrades.InitializeAsync();
            await upgrades.RecordCompletionAsync("Level01", 2, 12f, 500);

            Assert.That(await upgrades.TryPurchaseAsync(UpgradeKind.EcholocationSlowdown), Is.False, "needs 3 stars");

            var reloaded = new UpgradeService(save);
            await reloaded.InitializeAsync();
            Assert.That(reloaded.Level(UpgradeKind.EcholocationSlowdown), Is.Zero);
            Assert.That(reloaded.Credits, Is.EqualTo(500));
        }
    }
}
