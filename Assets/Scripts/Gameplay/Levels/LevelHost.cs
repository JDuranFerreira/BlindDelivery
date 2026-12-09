using System.Collections.Generic;
using System.Threading.Tasks;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using BlindDelivery.Core.UI;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Gameplay.Audio;
using BlindDelivery.Gameplay.Crates;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Sensory;
using BlindDelivery.Gameplay.UI;
using BlindDelivery.Services.UI;
using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Lives once in the Gameplay host scene (and in the Editor test scene). It owns the single
    /// level instance: unloads the old one, loads the next prefab by level id, and only then lets
    /// the result screen step aside — so the swap happens behind a full-screen UI, never on screen.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class LevelHost : MonoBehaviour, ISceneServiceConsumer
    {
        public const string LevelsResourceFolder = "Levels/";

        [SerializeField] string startLevelId = "MountainsTraining1";

        UIManager ui;
        SceneServiceBundle services;
        GameObject current;

        public static LevelHost Instance { get; private set; }

        /// <summary>Level id currently instantiated, or null before the first load.</summary>
        public string CurrentLevelId { get; private set; }

        public string NextLevelId => WorldRoute.Next(CurrentLevelId);

        public void Configure(SceneServiceBundle services)
        {
            this.services = services;
            ui = services.UI;
        }

        void Awake()
        {
            Instance = this;
            // Instantiate before scene-local systems run Start, so they see the real LevelData.
            if (!string.IsNullOrEmpty(startLevelId)) _ = LoadLevelAsync(startLevelId);
        }

        void Start()
        {
        }

        /// <summary>
        /// Replaces the level instance. The result screen stays visible while this runs; callers
        /// dismiss it only after the new level is in place.
        /// </summary>
        public async Task<bool> LoadLevelAsync(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return false;

            GameObject prefab = Resources.Load<GameObject>(LevelsResourceFolder + levelId);
            if (prefab == null)
            {
                Debug.LogError("[LevelHost] No level prefab at Resources/" + LevelsResourceFolder + levelId +
                               ". Create it from the level scene before running.", this);
                return false;
            }

            if (current != null)
            {
                // The host scene survives the swap, so per-run item state must be cleared here.
                ItemPlacementController placement = FindAnyObjectByType<ItemPlacementController>();
                placement?.ResetForValidation();
                ItemInteractionSystem interactions = FindAnyObjectByType<ItemInteractionSystem>();
                interactions?.ResetForValidation();

                Destroy(current);
                current = null;
                await Awaitable.NextFrameAsync();
            }

            // Items on Map are owned outside levels. Spend them on this level's tools before the
            // prefab exists, so prep cannot tick behind the menu. Time is frozen during the wait.
            await ShowAllocationAsync(prefab);

            current = Instantiate(prefab, transform);
            current.name = levelId;
            ComposeLevelInstance();
            WorldBackgroundPresenter.Apply(current, levelId);
            BindHostSystems();
            CurrentLevelId = levelId;
            AudioCueBridge audioBridge = FindAnyObjectByType<AudioCueBridge>();
            audioBridge?.PlayAmbience();
            audioBridge?.PlayCratePickup();
            return true;
        }

        async Task ShowAllocationAsync(GameObject prefab)
        {
            IReadOnlyList<ItemType> tools = GrantedTools(prefab);
            if (tools.Count == 0 || services == null || services.Upgrades == null ||
                services.Upgrades.Level(UpgradeKind.ItemsOnMap) <= 0) return;

            ExtraAllocationScreenView view = FindAnyObjectByType<ExtraAllocationScreenView>();
            if (view == null || ui == null) return;

            var confirmed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            view.Prepare(tools, _ => confirmed.TrySetResult(true));
            await ui.PushAsync(ScreenIds.ExtraAllocation);

            float previousScale = Time.timeScale;
            Time.timeScale = 0f;
            try { await confirmed.Task; }
            finally { Time.timeScale = previousScale; }
        }

        static IReadOnlyList<ItemType> GrantedTools(GameObject prefab)
        {
            var tools = new List<ItemType>();
            Level level = prefab != null ? prefab.GetComponentInChildren<Level>(true) : null;
            if (level == null || level.Data == null) return tools;

            foreach (ItemDefinitionAsset tool in level.Data.Tools)
            {
                if (tool == null || tool.Prefab == null || tool.Usage != ItemUsage.Guidance) continue;
                if (!tools.Contains(tool.Type)) tools.Add(tool.Type);
            }
            return tools;
        }

        /// <summary>
        /// The registry composes the host scene before this host loads a level prefab, so consumers
        /// inside that prefab (e.g. LevelFlowController) must be injected here, at instantiation.
        /// </summary>
        void ComposeLevelInstance()
        {
            if (services == null || current == null) return;
            foreach (ISceneServiceConsumer consumer in
                     current.GetComponentsInChildren<ISceneServiceConsumer>(true))
            {
                consumer.Configure(services);
            }
        }

        /// <summary>
        /// The host scene outlives each level prefab. Re-resolve every persistent system against
        /// the newly instantiated runner/geometry so replay and next-level keep working.
        /// </summary>
        public void BindHostSystems()
        {
            // Placement first: it registers the new level's authored items as solids.
            foreach (ItemPlacementController system in FindObjectsByType<ItemPlacementController>(FindObjectsSortMode.None))
            {
                system.BindLevel();
                var extras = new Dictionary<ItemType, int>();
                if (services != null && services.Upgrades != null)
                {
                    foreach (ItemType type in system.SupportedTypes)
                        extras[type] = services.Upgrades.ToolExtra(type);
                }
                system.BindToolExtras(extras);
            }
            foreach (ItemInteractionSystem system in FindObjectsByType<ItemInteractionSystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (SensorySystem system in FindObjectsByType<SensorySystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (CrateVisualSystem system in FindObjectsByType<CrateVisualSystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (ItemHudState system in FindObjectsByType<ItemHudState>(FindObjectsSortMode.None))
                system.BindLevel();

            // Bind the result screen to the new level's IResultState. Its view is part of the host
            // scene and Bind() ran before this level existed, so it would otherwise show UXML
            // placeholder values for score and time.
            foreach (ResultScreenView view in FindObjectsByType<ResultScreenView>(FindObjectsSortMode.None))
            {
                foreach (MonoBehaviour consumer in current.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (consumer is IResultState resultState)
                    {
                        view.BindResultState(resultState);
                        break;
                    }
                }
            }
        }

        /// <summary>NEXT action: keep the result screen up, swap level, then reveal the new one.</summary>
        public async Task<bool> ShowNextAsync()
        {
            string next = NextLevelId;
            if (string.IsNullOrEmpty(next)) return false;

            if (!await LoadLevelAsync(next)) return false;
            await DismissResultAsync();
            return true;
        }

        /// <summary>REPLAY action: same level, again behind the result screen.</summary>
        public async Task<bool> ReloadAsync()
        {
            string id = CurrentLevelId;
            if (string.IsNullOrEmpty(id)) return false;

            if (!await LoadLevelAsync(id)) return false;
            await DismissResultAsync();
            return true;
        }

        /// <summary>HUD escape hatch: same reload path as Replay, with an observable outcome.</summary>
        public Task<bool> ResetRunAsync()
            => string.IsNullOrEmpty(CurrentLevelId)
                ? Task.FromResult(false)
                : ReloadAsync();

        static async Task DismissResultAsync()
        {
            UIManager ui = LevelHost.Instance?.ui;
            if (ui == null) return;

            await ui.ResetToRootAsync(ScreenIds.ItemHud);
        }
    }
}
