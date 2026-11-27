using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Progress;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Services;
using BlindDelivery.Core.Upgrades;

namespace BlindDelivery.Services.Upgrades
{
    /// <summary>
    /// Phase 8 progression: the same IUpgradeService seam the fixed-step consumers already use,
    /// now backed by ISaveService. Reads stay synchronous (level checks happen every fixed step);
    /// mutations reload, decide in Core, persist, then publish to the in-memory mirror.
    /// </summary>
    public sealed class UpgradeService : IAppService, IUpgradeService
    {
        const string ServiceName = "Upgrades";
        const string ProgressKey = "progress";
        const string ResultsKey = "level_results";

        readonly ISaveService save;
        readonly object gate = new object();
        ProgressData progress = new ProgressData();
        LevelResultsData results = new LevelResultsData();

        public UpgradeService(ISaveService save = null)
        {
            this.save = save;
        }

        public string Name => ServiceName;

        public int Credits { get { lock (gate) return progress.credits; } }

        public int TotalStars { get { lock (gate) return ProgressRules.TotalStars(results); } }

        public async Task InitializeAsync(CancellationToken token = default)
        {
            if (save == null) return;

            ProgressData loadedProgress = await save.LoadAsync<ProgressData>(ProgressKey, token);
            LevelResultsData loadedResults = await save.LoadAsync<LevelResultsData>(ResultsKey, token);
            loadedProgress.EnsureShape();
            lock (gate)
            {
                progress = loadedProgress;
                results = loadedResults ?? new LevelResultsData();
            }
        }

        public PurchaseBlock CanPurchase(UpgradeKind kind)
        {
            lock (gate)
            {
                progress.EnsureShape();
                var snapshot = new ProgressData
                {
                    credits = progress.credits,
                    upgradeLevels = (int[])progress.upgradeLevels.Clone(),
                };
                return ProgressRules.CanPurchase(snapshot, ProgressRules.TotalStars(results), kind);
            }
        }

        public int Level(UpgradeKind kind)
        {
            lock (gate)
            {
                progress.EnsureShape();
                return progress.upgradeLevels[(int)kind];
            }
        }

        public bool IsUnlocked(UpgradeKind kind, int level)
            => level > 0 && Level(kind) >= level;

        public int ToolExtra(ItemType type)
        {
            lock (gate)
            {
                progress.EnsureShape();
                int index = (int)type;
                return index >= 0 && index < progress.itemExtras.Length ? progress.itemExtras[index] : 0;
            }
        }

        public async Task<bool> SetToolExtrasAsync(IReadOnlyDictionary<ItemType, int> extras)
        {
            int[] normalized = ProgressRules.NormalizeToolExtras(Level(UpgradeKind.ItemsOnMap), extras);
            if (normalized == null) return false;

            ProgressData working = save == null ? progress : await save.LoadAsync<ProgressData>(ProgressKey);
            working.EnsureShape();
            working.itemExtras = normalized;
            if (save != null) await save.SaveAsync(ProgressKey, working);
            lock (gate) progress = working;
            return true;
        }

        /// <summary>Legacy/test seam: sets a tier directly, bypassing the shop's gates.</summary>
        public void SetLevel(UpgradeKind kind, int level)
        {
            UpgradeDefinition definition = UpgradeCatalog.Get(kind);
            if (definition == null) throw new ArgumentOutOfRangeException(nameof(kind));
            if (level < 0 || level > definition.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));

            lock (gate)
            {
                progress.EnsureShape();
                progress.upgradeLevels[(int)kind] = level;
            }
        }

        public async Task<bool> TryPurchaseAsync(UpgradeKind kind)
        {
            ProgressData working = save == null ? progress : await save.LoadAsync<ProgressData>(ProgressKey);
            working.EnsureShape();
            int stars = TotalStars;
            if (!ProgressRules.Purchase(working, stars, kind)) return false;

            if (save != null) await save.SaveAsync(ProgressKey, working);
            lock (gate) progress = working;
            return true;
        }

        public async Task<int> RecordCompletionAsync(string levelId, int stars, float seconds, int credits)
        {
            ProgressData working = save == null ? progress : await save.LoadAsync<ProgressData>(ProgressKey);
            working.EnsureShape();
            int granted = ProgressRules.CompletionCredits(working, levelId, credits);
            if (granted <= 0) return 0;

            // The level flow owns results; refresh our mirror so the next shop read sees new stars.
            LevelResultsData refreshed = save == null ? results
                : await save.LoadAsync<LevelResultsData>(ResultsKey);
            if (save != null) await save.SaveAsync(ProgressKey, working);
            lock (gate)
            {
                progress = working;
                results = refreshed ?? new LevelResultsData();
            }
            return granted;
        }
    }
}
