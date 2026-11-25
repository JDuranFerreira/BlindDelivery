using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.UI;
using BlindDelivery.Services.UI;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public class UIManagerTests
    {
        sealed class FakeView : IScreenView
        {
            public FakeView(string id) { ScreenId = id; }

            public string ScreenId { get; }

            public Task ShowAsync(CancellationToken token = default) => Task.CompletedTask;

            public Task HideAsync(CancellationToken token = default) => Task.CompletedTask;
        }

        sealed class VisibilityView : IScreenView
        {
            public VisibilityView(string id) { ScreenId = id; }

            public string ScreenId { get; }

            public bool Visible { get; private set; }

            public Task ShowAsync(CancellationToken token = default)
            {
                Visible = true;
                return Task.CompletedTask;
            }

            public Task HideAsync(CancellationToken token = default)
            {
                Visible = false;
                return Task.CompletedTask;
            }
        }

        [Test]
        public void TryRegisterScreen_RegistersOnce_AndIgnoresRepeatedSceneRegistration()
        {
            var manager = new UIManager();
            var view = new FakeView("Hud");

            Assert.That(manager.TryRegisterScreen(view), Is.True);
            Assert.That(manager.TryRegisterScreen(view), Is.False);
            Assert.That(manager.TryRegisterScreen(new FakeView("Hud")), Is.False);
            Assert.That(manager.TryRegisterScreen(new FakeView("Pause")), Is.True);
        }

        [Test]
        public void TryRegisterScreen_RejectsInvalidIds()
        {
            var manager = new UIManager();

            Assert.That(manager.TryRegisterScreen(null), Is.False);
            Assert.That(manager.TryRegisterScreen(new FakeView("")), Is.False);
        }

        [Test]
        public async Task CloseOverlayAsync_ClosesShop_AndRevealsTheHud()
        {
            var manager = new UIManager();
            var hud = new VisibilityView("Hud");
            var shop = new VisibilityView("Shop");
            manager.TryRegisterScreen(hud);
            manager.TryRegisterScreen(shop);
            await manager.PushAsync("Hud");
            await manager.PushAsync("Shop");

            await manager.CloseOverlayAsync();

            Assert.That(shop.Visible, Is.False, "the shop must be hidden");
            Assert.That(hud.Visible, Is.True, "the player must land back on the HUD, not a blank screen");
            Assert.That(manager.CurrentScreenId, Is.EqualTo("Hud"));
            Assert.That(manager.IsRoot, Is.True);
            Assert.That(manager.ScreenCount, Is.EqualTo(1));
        }

        [Test]
        public async Task CloseOverlayAsync_RepeatedShopVisits_AlwaysReturnToHud()
        {
            var manager = new UIManager();
            var hud = new VisibilityView(ScreenIds.ItemHud);
            var shop = new VisibilityView("Shop");
            manager.TryRegisterScreen(hud);
            manager.TryRegisterScreen(shop);
            await manager.SetRootAsync(ScreenIds.ItemHud);

            for (int visit = 0; visit < 3; visit++)
            {
                await manager.PushAsync("Shop");
                Assert.That(shop.Visible, Is.True, "visit " + visit + ": shop must open");
                Assert.That(hud.Visible, Is.False, "visit " + visit + ": the HUD must step aside");

                await manager.CloseOverlayAsync();
                Assert.That(shop.Visible, Is.False, "visit " + visit + ": shop must close");
                Assert.That(hud.Visible, Is.True, "visit " + visit + ": HUD must come back");
                Assert.That(manager.ScreenCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task CloseOverlayAsync_ClosesSoleScreen_WhenNothingIsUnderneath()
        {
            var manager = new UIManager();
            var overlay = new VisibilityView("Shop");
            manager.TryRegisterScreen(overlay);
            await manager.PushAsync("Shop");

            await manager.CloseOverlayAsync();

            Assert.That(overlay.Visible, Is.False);
            Assert.That(manager.ScreenCount, Is.Zero);
        }

        [Test]
        public async Task ResetScreens_ClearsHistory_AndAllowsFreshViews()
        {
            var manager = new UIManager();
            var oldView = new FakeView("Hud");
            manager.TryRegisterScreen(oldView);
            await manager.PushAsync("Hud");

            manager.ResetScreens();

            Assert.That(manager.ScreenCount, Is.Zero);
            var freshView = new FakeView("Hud");
            Assert.That(manager.TryRegisterScreen(freshView), Is.True, "a scene reload must replace stale views");
        }
    }
}
