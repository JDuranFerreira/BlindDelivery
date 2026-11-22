using BlindDelivery.Core.Scenes;
using BlindDelivery.Core.Levels;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Scoring;
using BlindDelivery.Core.UI;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Closes the vertical-slice loop: watches the simulation, turns the run outcome into stars
    /// and a score, pushes the result screen and reloads the level on Replay. The rules stay in
    /// Core; this component only adapts them to the scene and the UI service.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelFlowController : MonoBehaviour, IResultState
    {
        [SerializeField] SimulationRunner runner;
        [SerializeField] ItemPlacementController items;
        [SerializeField] string resultScreenId = "Result";

        Level level;

        const string ResultsKey = "level_results";

        public bool HasResult { get; private set; }

        /// <summary>Level identity comes from authored data, not the host scene name.</summary>
        public string LevelId => level != null && level.Data != null
            ? level.Data.Id
            : SceneManager.GetActiveScene().name;

        public string NextLevelId => WorldRoute.Next(LevelId);

        public StarResult Result { get; private set; }

        public int Score { get; private set; }

        public float ElapsedSeconds { get; private set; }

        public float BestSeconds { get; private set; }

        void OnEnable()
        {
            if (runner == null) runner = FindAnyObjectByType<SimulationRunner>();
            if (items == null) items = FindAnyObjectByType<ItemPlacementController>();
            if (level == null) level = FindAnyObjectByType<Level>();
            if (runner == null) return;

            runner.RunDelivered += OnRunDelivered;
            runner.RunFailed += OnRunFailed;
        }

        void OnDisable()
        {
            if (runner == null) return;
            runner.RunDelivered -= OnRunDelivered;
            runner.RunFailed -= OnRunFailed;
        }

        void OnRunDelivered()
        {
            Finish(StarCalculator.Calculate(runner.Crates != null ? runner.Crates.Count : 0));
        }

        void OnRunFailed()
        {
            Finish(StarCalculator.Calculate(0));
        }

        void Finish(StarResult result)
        {
            if (HasResult) return;

            HasResult = true;
            Result = result;
            Score = items != null && items.Budget != null ? items.Budget.Points : 0;
            ElapsedSeconds = runner != null ? runner.RunSeconds : 0f;
            _ = PersistResultAsync();

            if (AppBootstrap.Instance == null ||
                !AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
            {
                Debug.LogError("[LevelFlowController] UIManager is not registered; cannot show the result screen.", this);
                return;
            }

            _ = ui.PushAsync(resultScreenId);
        }

        async System.Threading.Tasks.Task PersistResultAsync()
        {
            if (AppBootstrap.Instance == null ||
                !AppBootstrap.Instance.Services.TryGet<ISaveService>(out ISaveService save))
            {
                return;
            }

            string levelId = LevelId;
            var results = await save.LoadAsync<LevelResultsData>(ResultsKey);
            int stars = Result.Stars + Result.BonusStars;
            results.Record(levelId, ElapsedSeconds, stars);
            await save.SaveAsync(ResultsKey, results);

            // One-time completion reward. The service tracks paid levels, so replays grant nothing.
            if (AppBootstrap.Instance != null &&
                AppBootstrap.Instance.Services.TryGet<IUpgradeService>(out IUpgradeService upgrades))
            {
                await upgrades.RecordCompletionAsync(
                    levelId, stars, ElapsedSeconds, UpgradeCatalog.CreditsPerLevel);
            }

            float best = results.BestTime(levelId);
            BestSeconds = best < float.MaxValue ? best : 0f;
        }

        public void Replay()
        {
            // The result screen stays up while LevelHost swaps the instance, then dismisses it.
            if (LevelHost.Instance != null)
            {
                _ = LevelHost.Instance.ReloadAsync();
                return;
            }

            string scene = SceneManager.GetActiveScene().name;
            if (AppBootstrap.Instance != null &&
                AppBootstrap.Instance.Services.TryGet<ISceneLoader>(out ISceneLoader loader))
            {
                _ = loader.LoadAsync(scene);
                return;
            }

            SceneManager.LoadScene(scene);
        }
    }
}
