using BlindDelivery.Core.Scenes;
using BlindDelivery.Core.UI;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Main menu screen. Settings lives here (not in the gameplay HUD), so the in-game action bar
    /// stays focused on tools and the shop. Play hands over to the Gameplay host scene.
    /// </summary>
    public sealed class MainMenuView : ToolkitScreenView, ISceneServiceConsumer
    {
        [Header("Sprites (assign in Inspector)")]
        [SerializeField] Sprite backgroundSprite;
        [SerializeField] Sprite logoSprite;
        [SerializeField] Sprite buttonSprite;
        [SerializeField] Sprite coinSprite;

        UIManager ui;
        ISceneLoader scenes;

        Image background;
        Image logo;
        Image coinIcon;
        Label coinCount;

        public void Configure(SceneServiceBundle services)
        {
            ui = services.UI;
            scenes = services.Scenes;
        }

        void Start()
        {
            if (ui != null) _ = ui.SetRootAsync(ScreenId);
        }

        protected override void Bind(VisualElement root)
        {
            background = Find<Image>("Background");
            if (background != null)
            {
                background.sprite = backgroundSprite;
                background.scaleMode = ScaleMode.StretchToFill;
                if (backgroundSprite == null)
                    Debug.LogWarning($"[{GetType().Name}] backgroundSprite is not assigned.", this);
            }

            logo = Find<Image>("Logo");
            if (logo != null)
            {
                logo.sprite = logoSprite;
                if (logoSprite == null)
                    Debug.LogWarning($"[{GetType().Name}] logoSprite is not assigned.", this);
            }

            coinIcon = Find<Image>("CoinIcon");
            if (coinIcon != null)
            {
                coinIcon.sprite = coinSprite;
                if (coinSprite == null)
                    Debug.LogWarning($"[{GetType().Name}] coinSprite is not assigned.", this);
            }

            coinCount = Find<Label>("CoinCount");

            Button play = Find<Button>("PlayButton");
            if (play != null)
            {
                play.clicked += StartGame;
                ApplyButtonSprite(play);
            }

            Button perks = Find<Button>("PerksButton");
            if (perks != null)
            {
                ApplyButtonSprite(perks);
            }

            Button settings = Find<Button>("SettingsButton");
            if (settings != null)
            {
                settings.clicked += OpenSettings;
                ApplyButtonSprite(settings);
            }
        }

        void ApplyButtonSprite(Button button)
        {
            if (buttonSprite == null) return;
            button.style.backgroundImage = new StyleBackground(buttonSprite);
        }

        void StartGame()
        {
            if (scenes != null) _ = scenes.LoadAsync("Gameplay");
        }

        void OpenSettings()
        {
            if (ui != null) _ = ui.PushAsync(ScreenIds.Settings);
        }
    }
}
