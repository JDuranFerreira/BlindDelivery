using BlindDelivery.Core.Scoring;
using BlindDelivery.Core.Scenes;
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

            ResultPresentation presentation = ResultPresentation.Create(
                state.Result, state.Score, state.ElapsedSeconds, state.BestSeconds);
            SetText(title, presentation.Title);
            SetText(stars, presentation.Status);
            SetText(bonus, presentation.Bonus);
            SetText(score, presentation.Score);
            SetText(time, presentation.Time);
            SetText(best, presentation.Best);
        }
    }
}
