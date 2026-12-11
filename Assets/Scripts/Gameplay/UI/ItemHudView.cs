using System.Threading;
using System.Threading.Tasks;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.UI;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Minimal item HUD: credits counter top-left, prep countdown center,
    /// selected tool bottom-center, circular action buttons bottom-right.
    /// </summary>
    public sealed class ItemHudView : ToolkitScreenView, IPointerBlocker, ISceneServiceConsumer
    {
        [Header("Sprites (assign in Inspector)")]
        [SerializeField] UnityEngine.Object stateSource;
        [SerializeField] Sprite[] toolIcons = new Sprite[11];

        Label credits;
        Image creditsIcon;
        Label prepCountdown;
        Image selectedToolIcon;
        Label selectedToolCount;

        IItemHudState state;
        UIManager ui;
        LevelHost runReset;
        float lastUiClick;

        public bool BlocksWorldInput => Time.unscaledTime - lastUiClick < 0.25f;

        public override Task HideAsync(CancellationToken token = default)
        {
            lastUiClick = 0f;
            return base.HideAsync(token);
        }

        public void Configure(SceneServiceBundle services)
        {
            ui = services.UI;
            runReset = services.RunReset;
        }

        protected override void Bind(VisualElement root)
        {
            state = stateSource as IItemHudState;
            if (state == null)
            {
                foreach (MonoBehaviour candidate in FindObjectsByType<MonoBehaviour>())
                {
                    if (candidate is IItemHudState found)
                    {
                        state = found;
                        break;
                    }
                }
            }

            credits = Find<Label>("Credits");
            creditsIcon = Find<Image>("CreditsIcon");
            prepCountdown = Find<Label>("PrepCountdown");
            selectedToolIcon = Find<Image>("SelectedToolIcon");
            selectedToolCount = Find<Label>("SelectedToolCount");

            shopButton = Find<Button>("ShopButton");
            if (shopButton != null)
            {
                shopButton.tooltip = "Open shop";
                shopButton.clicked += OpenShop;
            }

            resetButton = Find<Button>("ResetButton");
            if (resetButton != null)
            {
                resetButton.tooltip = "Restart level";
                resetButton.clicked += ResetRun;
            }
        }

        Button shopButton;
        Button resetButton;

        void OpenShop()
        {
            lastUiClick = Time.unscaledTime;
            if (ui == null)
            {
                Debug.LogWarning("[ItemHudView] UIManager was not injected; shop button is inactive.", this);
                return;
            }
            _ = ui.PushAsync(ScreenIds.Shop);
        }

        void ResetRun()
        {
            lastUiClick = Time.unscaledTime;
            if (runReset == null)
            {
                Debug.LogWarning("[ItemHudView] LevelHost was not injected; reset button is inactive.", this);
                return;
            }
            _ = runReset.ResetRunAsync();
        }

        void Update()
        {
            if (state == null) return;

            // Credits counter top-left
            SetText(credits, state.Points.ToString());

            // Prep countdown center (only during prep)
            if (prepCountdown != null)
            {
                if (state.IsPreparing)
                {
                    prepCountdown.style.display = DisplayStyle.Flex;
                    prepCountdown.text = Mathf.CeilToInt(state.PrepRemainingSeconds).ToString();
                }
                else
                {
                    prepCountdown.style.display = DisplayStyle.None;
                }
            }

            // Selected tool bottom-center
            if (state.SelectedTool.HasValue)
            {
                if (selectedToolIcon != null)
                    selectedToolIcon.sprite = IconFor(state.SelectedTool.Value);

                int remaining = state.RemainingFor(state.SelectedTool.Value);
                SetText(selectedToolCount, remaining.ToString());

                if (selectedToolIcon != null) selectedToolIcon.style.display = DisplayStyle.Flex;
                if (selectedToolCount != null) selectedToolCount.style.display = DisplayStyle.Flex;
            }
            else
            {
                if (selectedToolIcon != null) selectedToolIcon.style.display = DisplayStyle.None;
                if (selectedToolCount != null) selectedToolCount.style.display = DisplayStyle.None;
            }
        }

        Sprite IconFor(ItemType type)
        {
            int index = (int)type;
            return index >= 0 && index < toolIcons.Length ? toolIcons[index] : null;
        }

        protected static void SetText(Label label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}
