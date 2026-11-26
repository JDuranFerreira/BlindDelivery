using BlindDelivery.Core.Scenes;
using BlindDelivery.Core.Scoring;
using BlindDelivery.Core.UI;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// End-of-run screen: normal stars, gold bonus stars and the efficiency score, plus a single
    /// Replay action so a first-time tester can restart without help (Tech Plan phase 6).
    /// </summary>
    public sealed class ResultScreenView : ToolkitScreenView, ISceneServiceConsumer
    {
        [SerializeField] UnityEngine.Object stateSource;

        ISceneLoader scenes;

        Label title;
        Label stars;
        Label bonus;
        Label score;
        Label time;
        Label best;
        Button nextButton;
        IResultState state;

        public void Configure(SceneServiceBundle services)
        {
            scenes = services.Scenes;
        }

        protected override void Bind(VisualElement root)
        {
            // The result screen starts hidden; UIManager.PushAsync removes this class via ShowAsync.
            Root?.AddToClassList("screen-hidden");

            ResolveState();

            title = Find<Label>("ResultTitle");
            stars = Find<Label>("Stars");
            bonus = Find<Label>("Bonus");
            score = Find<Label>("Score");
            time = Find<Label>("Time");
            best = Find<Label>("Best");

            Button replay = Find<Button>("Replay");
            if (replay != null) replay.clicked += () => state?.Replay();

            nextButton = Find<Button>("NextLevel");
            if (nextButton != null) nextButton.clicked += LoadNext;
        }

        /// <summary>
        /// Binds the run state after the level prefab is instantiated. Bind() runs at host-scene
        /// startup, before a runtime-loaded level's IResultState exists in the scene.
        /// </summary>
        public void BindResultState(IResultState source) => state = source;

        void ResolveState()
        {
            state = stateSource as IResultState;
            if (state != null) return;

            foreach (MonoBehaviour candidate in FindObjectsByType<MonoBehaviour>())
            {
                if (candidate is IResultState found)
                {
                    state = found;
                    return;
                }
            }
        }

        void LoadNext()
        {
            // Keep the result screen up: it is the full-screen cover while the old level is
            // destroyed and the next one instantiated. LevelHost dismisses it when ready.
            if (LevelHost.Instance != null)
            {
                _ = LevelHost.Instance.ShowNextAsync();
                return;
            }

            string next = state != null ? state.NextLevelId : null;
            if (string.IsNullOrEmpty(next)) return;

            if (scenes != null) _ = scenes.LoadAsync(next);
        }

        void Update()
        {
            if (state == null) ResolveState();
            if (state == null || !state.HasResult) return;

            if (nextButton != null)
                nextButton.style.display = string.IsNullOrEmpty(state.NextLevelId)
                    ? DisplayStyle.None : DisplayStyle.Flex;

            StarResult result = state.Result;
            SetText(title, result.Failed ? "RUN FAILED" : "DELIVERED");
            SetText(stars, result.Failed ? "No crates reached the door" : result.Rating);
            SetText(bonus, result.PlusPlus ? "++ GOLD BONUS" : result.BonusStars > 0 ? "+ GOLD BONUS" : string.Empty);
            SetText(score, "Score  " + state.Score);
            SetText(time, "Time  " + state.ElapsedSeconds.ToString("0.0") + "s");
            SetText(best, "Best  " + (state.BestSeconds > 0f ? state.BestSeconds.ToString("0.0") + "s" : "-"));
        }
    }
}
