using System.Threading.Tasks;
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
    public sealed class LevelHost : MonoBehaviour
    {
        public const string LevelsResourceFolder = "Levels/";

        [SerializeField] string startLevelId = "Tutorial01";

        GameObject current;

        public static LevelHost Instance { get; private set; }

        /// <summary>Level id currently instantiated, or null before the first load.</summary>
        public string CurrentLevelId { get; private set; }

        public string NextLevelId => WorldRoute.Next(CurrentLevelId);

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

            current = Instantiate(prefab, transform);
            current.name = levelId;
            WorldBackgroundPresenter.Apply(current, levelId);
            BindHostSystems();
            CurrentLevelId = levelId;
            return true;
        }

        /// <summary>
        /// The host scene outlives each level prefab. Re-resolve every persistent system against
        /// the newly instantiated runner/geometry so replay and next-level keep working.
        /// </summary>
        public void BindHostSystems()
        {
            // Placement first: it registers the new level's authored items as solids.
            foreach (ItemPlacementController system in FindObjectsByType<ItemPlacementController>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (ItemInteractionSystem system in FindObjectsByType<ItemInteractionSystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (SensorySystem system in FindObjectsByType<SensorySystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (CrateVisualSystem system in FindObjectsByType<CrateVisualSystem>(FindObjectsSortMode.None))
                system.BindLevel();
            foreach (ItemHudState system in FindObjectsByType<ItemHudState>(FindObjectsSortMode.None))
                system.BindLevel();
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

        static async Task DismissResultAsync()
        {
            if (AppBootstrap.Instance == null ||
                !AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
            {
                return;
            }

            await ui.ResetToRootAsync("ItemHud");
        }
    }
}
