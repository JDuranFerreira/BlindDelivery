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

        [Header("Font")]
        [SerializeField] Font pixeloidFont;

        UIManager ui;
        ISceneLoader scenes;

        Image logo;
        Label buildVersion;

        public void Configure(SceneServiceBundle services)
        {
            ui = services.UI;
            scenes = services.Scenes;
        }

        void Start()
        {
            // MainMenu has no ToolkitScreenRegistry (that lives in the Gameplay host), so
            // Configure() is never called for us. Resolve the UI and scene services directly
            // from the bootstrap registry, same as ItemPlacementController does.
            if (ui == null || scenes == null)
            {
                if (AppBootstrap.Instance != null)
                {
                    AppBootstrap.Instance.Services.TryGet<UIManager>(out ui);
                    AppBootstrap.Instance.Services.TryGet<ISceneLoader>(out scenes);
                }
            }

            if (ui != null)
            {
                ui.TryRegisterScreen(this);
                _ = ui.SetRootAsync(ScreenId);
            }
        }

        protected override void Bind(VisualElement root)
        {
            // Paint the full-screen background on the root element so it stretches behind everything.
            if (backgroundSprite != null)
            {
                root.style.backgroundImage = new StyleBackground(backgroundSprite);
                root.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(
                    new Length(100, LengthUnit.Percent),
                    new Length(100, LengthUnit.Percent)));
            }
            else
            {
                Debug.LogWarning($"[{GetType().Name}] backgroundSprite is not assigned.", this);
            }

            logo = Find<Image>("Logo");
            if (logo != null)
            {
                logo.sprite = logoSprite;
                if (logoSprite == null)
                    Debug.LogWarning($"[{GetType().Name}] logoSprite is not assigned.", this);
            }

            buildVersion = Find<Label>("BuildVersion");
            if (buildVersion != null)
            {
                buildVersion.text = Application.version;
                ApplyFont(buildVersion);
            }

            Button play = Find<Button>("PlayButton");
            if (play != null)
            {
                play.clicked += StartGame;
                ApplyButtonSprite(play);
                ApplyFont(play);
            }

            Button perks = Find<Button>("PerksButton");
            if (perks != null)
            {
                ApplyButtonSprite(perks);
                ApplyFont(perks);
            }

            Button settings = Find<Button>("SettingsButton");
            if (settings != null)
            {
                settings.clicked += OpenSettings;
                ApplyButtonSprite(settings);
                ApplyFont(settings);
            }
        }

        void ApplyFont(VisualElement element)
        {
            if (pixeloidFont == null) return;
            if (element is TextElement text)
                text.style.unityFont = pixeloidFont;
            else if (element is Button button)
                button.style.unityFontDefinition = new StyleFontDefinition(pixeloidFont);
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
