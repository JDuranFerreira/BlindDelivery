using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Services;
using BlindDelivery.Core.UI;

namespace BlindDelivery.Services.UI
{
    /// <summary>
    /// The navigation service (goal system #6). It owns the screen registry, the pure
    /// <see cref="ScreenStack"/> and the pure <see cref="PopupQueue"/>; the actual view
    /// Show/Hide calls go through <see cref="IScreenView"/> so the whole flow runs in EditMode
    /// tests with fake views. One invariant carries the design: inside a region of the app, only
    /// the top of the stack is visible - pushing hides the previous top, backing reveals it again,
    /// so no screen ever fights another for input.
    ///
    /// The service stays plain C# (an <see cref="IAppService"/>, not a MonoBehaviour): views are
    /// registered by whatever composes them, popups reach the engine through an
    /// <see cref="IPopupHost"/> the game binds. Android's physical back button is a M4 input
    /// concern - the hook is <see cref="CloseOverlayAsync"/>, which the input service will call.
    /// </summary>
    public sealed class UIManager : IAppService
    {
        const string ServiceName = "UI";

        readonly ScreenStack screens = new ScreenStack();
        readonly PopupQueue popups = new PopupQueue();
        readonly Dictionary<string, IScreenView> screensById = new Dictionary<string, IScreenView>();

        IPopupHost popupHost;

        public string Name => ServiceName;

        /// <summary>Read-only navigation state for callers; mutation stays inside this module.</summary>
        public string CurrentScreenId => screens.Current?.ScreenId;

        public int ScreenCount => screens.Count;

        public bool IsRoot => screens.Count == 1;

        public Task InitializeAsync(CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Makes a view navigable. Two views with one id need two ids, not an excuse.</summary>
        public void RegisterScreen(IScreenView view)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (string.IsNullOrWhiteSpace(view.ScreenId))
            {
                throw new InvalidOperationException("A screen needs a non-empty id.");
            }

            if (screensById.ContainsKey(view.ScreenId))
            {
                throw new InvalidOperationException(
                    $"Screen id '{view.ScreenId}' is registered a second time.");
            }

            screensById[view.ScreenId] = view;
        }

        /// <summary>
        /// Idempotent registration for scene-local view registries: a view already registered (for
        /// example after a scene reload) is left alone instead of throwing.
        /// </summary>
        public bool TryRegisterScreen(IScreenView view)
        {
            if (view == null || string.IsNullOrWhiteSpace(view.ScreenId)) return false;
            if (screensById.ContainsKey(view.ScreenId)) return false;

            RegisterScreen(view);
            return true;
        }

        /// <summary>
        /// Drops every registered view and the navigation history. Scene-local views die on a
        /// scene reload while this service survives, so the new scene must start from an empty
        /// registry rather than hold references to destroyed views (GDD §2 replay).
        /// </summary>
        public void ResetScreens()
        {
            screens.Clear();
            screensById.Clear();
        }

        /// <summary>Sets the root of the region and drops the whole history.</summary>
        public Task SetRootAsync(string screenId, CancellationToken token = default)
            => ResetToRootAsync(screenId, token);

        /// <summary>Shows a screen on top of the current one. Idempotent when it is already top.</summary>
        public async Task PushAsync(string screenId, CancellationToken token = default)
        {
            IScreenView next = Require(screenId);
            IScreenView previous = screens.Current;

            if (previous != null && ReferenceEquals(previous, next))
            {
                return;
            }

            screens.Push(next);
            if (previous != null)
            {
                await previous.HideAsync(token).ConfigureAwait(true);
            }

            await next.ShowAsync(token).ConfigureAwait(true);
        }

        /// <summary>One step of back navigation: pop the top and show what is below it.</summary>
        async Task<bool> BackAsync(CancellationToken token = default)
        {
            IScreenView top = screens.Current;
            if (top == null || !screens.TryPop(out IScreenView revealed))
            {
                return false;
            }

            await top.HideAsync(token).ConfigureAwait(true);
            if (revealed != null)
            {
                await revealed.ShowAsync(token).ConfigureAwait(true);
            }

            return true;
        }

        /// <summary>
        /// Closes an overlay without stranding the player: when a screen sits below it, that
        /// screen is revealed again; when it is the only entry it is simply closed. Use this for
        /// shop/settings close buttons — <see cref="CloseTopAsync"/> is only for end-of-run
        /// screens that intentionally replace the whole region.
        /// </summary>
        public Task<bool> CloseOverlayAsync(CancellationToken token = default)
            => screens.Count > 1 ? BackAsync(token) : CloseTopAsync(token);

        /// <summary>Internal policy for closing the only screen in the region.</summary>
        async Task<bool> CloseTopAsync(CancellationToken token = default)
        {
            IScreenView top = screens.Current;
            if (top == null) return false;

            screens.Clear();
            await top.HideAsync(token).ConfigureAwait(true);
            return true;
        }

        /// <summary>
        /// Hides every registered screen except the root, then leaves only that root on the stack.
        /// Used when a host swaps levels: overlays left open by the previous run must not survive.
        /// </summary>
        public async Task ResetToRootAsync(string rootId, CancellationToken token = default)
        {
            IScreenView root = Require(rootId);
            foreach (IScreenView view in screensById.Values)
            {
                if (view != root) await view.HideAsync(token).ConfigureAwait(true);
            }

            screens.Clear();
            screens.Push(root);
            await root.ShowAsync(token).ConfigureAwait(true);
        }

        /// <summary>Queues a popup. Duplicates of the active or a queued id are dropped to one.</summary>
        public void EnqueuePopup(PopupRequest request) => popups.Enqueue(request);

        /// <summary>Replaces the queue. It does not dismiss an already-started popup.</summary>
        public void ClearPopups() => popups.Clear();

        /// <summary>Which host shows the queued popups. Bind once; a second bind replaces it.</summary>
        public void BindPopups(IPopupHost host)
        {
            popupHost = host ?? throw new ArgumentNullException(nameof(host));
        }

        /// <summary>
        /// Shows queued popups one by one through the bound host. Blocks until the queue is empty
        /// (or throws when nobody is bound - a silent drop would swallow game feedback).
        /// </summary>
        public async Task PumpPopupsAsync(CancellationToken token = default)
        {
            if (popupHost == null)
            {
                throw new InvalidOperationException(
                    "No IPopupHost bound. Call BindPopups before pumping.");
            }

            while (popups.TryStartNext(out PopupRequest next))
            {
                await popupHost.ShowAsync(next, token).ConfigureAwait(true);
                popups.TryComplete(out _);
            }
        }

        IScreenView Require(string screenId)
        {
            if (string.IsNullOrWhiteSpace(screenId))
            {
                throw new ArgumentException("A screen id is required.", nameof(screenId));
            }

            if (!screensById.TryGetValue(screenId, out IScreenView view))
            {
                throw new InvalidOperationException(
                    $"No screen registered as '{screenId}'. Call RegisterScreen first.");
            }

            return view;
        }
    }
}
