using BlindDelivery.Core.Scenes;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Main menu screen. Settings lives here (not in the gameplay HUD), so the in-game action bar
    /// stays focused on tools and the shop. Play hands over to the Gameplay host scene.
    /// </summary>
    public sealed class MainMenuView : ToolkitScreenView
    {
        void Start()
        {
            if (AppBootstrap.Instance != null &&
                AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
            {
                _ = ui.SetRootAsync(ScreenId);
            }
        }

        protected override void Bind(VisualElement root)
        {
            Button play = Find<Button>("PlayButton");
            if (play != null) play.clicked += StartGame;

            Button settings = Find<Button>("SettingsButton");
            if (settings != null) settings.clicked += OpenSettings;
        }

        void StartGame()
        {
            if (AppBootstrap.Instance != null &&
                AppBootstrap.Instance.Services.TryGet<ISceneLoader>(out ISceneLoader loader))
            {
                _ = loader.LoadAsync("Gameplay");
            }
        }

        void OpenSettings()
        {
            if (AppBootstrap.Instance != null &&
                AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
            {
                _ = ui.PushAsync("Settings");
            }
        }
    }
}
