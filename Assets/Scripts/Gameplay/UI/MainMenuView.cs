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
        UIManager ui;
        ISceneLoader scenes;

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
            Button play = Find<Button>("PlayButton");
            if (play != null) play.clicked += StartGame;

            Button settings = Find<Button>("SettingsButton");
            if (settings != null) settings.clicked += OpenSettings;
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
