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
        public async Task SuccessfulSceneLoad_FadesInExactlyOnce()
        {
            var overlay = new ProductionLikeOverlay();
            TransitionSceneLoader loader = NewLoader(overlay, _ => new FinishedOperation());

            await loader.LoadAsync("Gameplay");

            Assert.That(overlay.FadeOutCount, Is.EqualTo(1));
            Assert.That(overlay.FadeInCount, Is.EqualTo(1),
                "A successful load must not fade the cover back in a second time.");
        }

        [Test]
        public void FailedSceneLoad_FadesTheCoverBackIn()
        {
            var overlay = new ProductionLikeOverlay();
            var loader = new TransitionSceneLoader(new EventBus(), overlay, () => Task.CompletedTask,
                _ => throw new InvalidOperationException("scene missing from Build Settings"));

            Assert.ThrowsAsync<InvalidOperationException>(() => loader.LoadAsync("Gameplay"));
            Assert.That(overlay.FadeInCount, Is.EqualTo(1),
                "A failed load must uncover the screen or the player is locked behind the cover.");
        }

        [Test]
        public void CancelledSceneLoad_FadesTheCoverBackIn()
        {
            var overlay = new ProductionLikeOverlay();
            using var source = new CancellationTokenSource();
            var operation = new CancellingOperation(source);
            TransitionSceneLoader loader = NewLoader(overlay, _ => operation);

            Assert.ThrowsAsync<TaskCanceledException>(() => loader.LoadAsync("Gameplay", source.Token));
            Assert.That(overlay.FadeInCount, Is.EqualTo(1),
                "Cancellation must not leave the opaque cover blocking input.");
        }

        static TransitionSceneLoader NewLoader(
            ISceneTransitionOverlay overlay, Func<string, ISceneOperation> createOperation) =>
            new TransitionSceneLoader(new EventBus(), overlay, () => Task.CompletedTask, createOperation);

        sealed class ProductionLikeOverlay : ISceneTransitionOverlay
        {
            public int FadeInCount { get; private set; }
            public int FadeOutCount { get; private set; }
            public bool IsVisible { get; private set; }

            public Task FadeOutAsync(CancellationToken token = default)
            {
                FadeOutCount++;
                IsVisible = true;
                return Task.CompletedTask;
            }

            public void SetProgress(float progress01) { }

            public Task FadeInAsync(CancellationToken token = default)
            {
                FadeInCount++;
                IsVisible = false; // exactly what SceneFadeOverlay does at the end of its fade-in
                return Task.CompletedTask;
            }
        }

        sealed class FinishedOperation : ISceneOperation
        {
            public float Progress => 1f;
            public bool IsDone => true;
            public bool ActivationRequested => true;
            public Task ActivateAsync(CancellationToken token = default) => Task.CompletedTask;
            public Task WaitOneFrameAsync(CancellationToken token = default) => Task.CompletedTask;
        }

        sealed class CancellingOperation : ISceneOperation
        {
            readonly CancellationTokenSource source;
            public CancellingOperation(CancellationTokenSource source) => this.source = source;
            public float Progress => 0f;
            public bool IsDone => false;
            public bool ActivationRequested => false;
            public Task ActivateAsync(CancellationToken token = default) => Task.CompletedTask;
            public Task WaitOneFrameAsync(CancellationToken token = default)
            {
                source.Cancel();
                return Task.CompletedTask;
            }
        }
    }
}
