using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Purchases;

namespace BlindDelivery.Services.Purchases
{
    /// <summary>
    /// The BlindDelivery's default store: buys succeed in Editor/development builds so the flow is
    /// playable, and fail gracefully in shipping builds until a real IAP provider replaces this
    /// seam. Nothing was ever owned.
    /// </summary>
    public sealed class StubStoreSink : IStoreSink
    {
        /// <summary>
        /// Stubs grant free purchases only in the Editor and development builds. A shipping build
        /// gets graceful failures until a real IAP provider replaces this seam.
        /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const bool GrantsPurchasesByDefault = true;
#else
        public const bool GrantsPurchasesByDefault = false;
#endif

        Func<string, bool> nextOutcome;
        readonly List<ProductData> registered = new List<ProductData>();
        readonly List<string> restoreOwned = new List<string>();

        public int InitializeCount { get; private set; }

        public IReadOnlyList<ProductData> RegisteredProducts => registered;

        public string LastProductId { get; private set; }

        public bool IsInitialized { get; private set; }

        public StubStoreSink()
        {
            // Development builds stay playable; shipping builds refuse rather than give free items.
            nextOutcome = _ => GrantsPurchasesByDefault;
        }

        /// <summary>Scripted outcome per purchase attempt (success by default).</summary>
        public StubStoreSink WithOutcome(Func<string, bool> outcomeFactory)
        {
            nextOutcome = outcomeFactory;
            return this;
        }

        /// <summary>Scripted owned ids for the store-level restore.</summary>
        public StubStoreSink WithRestoreOwned(IReadOnlyCollection<string> ownedIds)
        {
            restoreOwned.Clear();
            restoreOwned.AddRange(ownedIds);
            return this;
        }

        public void Initialize(IReadOnlyCollection<ProductData> products)
        {
            InitializeCount++;
            IsInitialized = true;
            registered.Clear();
            registered.AddRange(products);
        }

        public void Purchase(string productId, Action<string, bool> callback)
        {
            LastProductId = productId;
            callback(productId, nextOutcome(productId));
        }

        public Task<IReadOnlyCollection<string>> RestoreOwnedAsync(CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyCollection<string>>(restoreOwned);
        }
    }
}

