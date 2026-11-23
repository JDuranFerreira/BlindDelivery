using System;
using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Scenes;
using BlindDelivery.Services.Events;
using BlindDelivery.Services.Scenes;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class TransitionSceneLoaderTests
    {
        [Test]
        public void FailedSceneLoad_FadesTheCoverBackIn()
        {
            var overlay = new CountingOverlay();
            var loader = new TransitionSceneLoader(new EventBus(), overlay, () => Task.CompletedTask);

            Assert.ThrowsAsync<InvalidOperationException>(
                () => loader.LoadAsync("__Scene_Not_In_Build_Settings__"));

            Assert.That(overlay.FadeInCount, Is.EqualTo(1),
                "A failed load must uncover the screen or the player is locked behind the cover.");
        }

        sealed class CountingOverlay : ISceneTransitionOverlay
        {
            public int FadeInCount { get; private set; }
            public int FadeOutCount { get; private set; }
            public bool IsVisible { get; private set; } = true;

            public Task FadeOutAsync(CancellationToken token = default)
            {
                FadeOutCount++;
                return Task.CompletedTask;
            }

            public void SetProgress(float progress01) { }

            public Task FadeInAsync(CancellationToken token = default)
            {
                FadeInCount++;
                return Task.CompletedTask;
            }
        }
    }
}
