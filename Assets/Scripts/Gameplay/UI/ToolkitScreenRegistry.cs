using System.Collections.Generic;
using BlindDelivery.Core.Events;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Scenes;
using BlindDelivery.Core.Services;
using BlindDelivery.Core.Settings;
using BlindDelivery.Core.Run;
using BlindDelivery.Core.UI;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Services.UI;
using UnityEngine;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Scene-local composition adapter: resolves services once from the bootstrap registry and
    /// injects them into every consumer. Views own rendering; UIManager owns navigation.
    /// Registration is idempotent so a scene reload cannot double-register a screen id.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-900)]
    public sealed class ToolkitScreenRegistry : MonoBehaviour
    {
        void Awake()
        {
            if (AppBootstrap.Instance == null)
            {
                Debug.LogError("[ToolkitScreenRegistry] AppBootstrap is missing.", this);
                return;
            }

            ServiceRegistry services = AppBootstrap.Instance.Services;
            services.TryGet<UIManager>(out UIManager manager);
            services.TryGet<IUpgradeService>(out IUpgradeService upgrades);
            services.TryGet<ISettingsService>(out ISettingsService settings);
            services.TryGet<IEventBus>(out IEventBus events);
            services.TryGet<ISceneLoader>(out ISceneLoader scenes);
            services.TryGet<ISaveService>(out ISaveService save);

            var consumers = new List<ISceneServiceConsumer>();
            foreach (MonoBehaviour candidate in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (candidate is ISceneServiceConsumer consumer) consumers.Add(consumer);
            }

            LevelHost runReset = FindAnyObjectByType<LevelHost>();
            var runs = new RunContextProvider();
            var bundle = new SceneServiceBundle(manager, upgrades, settings, events, scenes, save, runReset, runs);
            foreach (ISceneServiceConsumer consumer in consumers) consumer.Configure(bundle);

            if (manager == null)
            {
                Debug.LogError("[ToolkitScreenRegistry] UIManager is not registered.", this);
                return;
            }

            // This service survives scene reloads; its views do not. Drop stale registrations
            // before wiring this scene's screens so replay never shows a destroyed view.
            manager.ResetScreens();

            bool hasHud = false;
            foreach (ToolkitScreenView view in FindObjectsByType<ToolkitScreenView>())
            {
                manager.TryRegisterScreen(view);
                hasHud |= view.ScreenId == HudScreenId;
            }

            // The HUD is the root of the gameplay region. Without a root, pushing the shop leaves
            // no screen underneath it, so closing the overlay can strand the player on a blank
            // screen instead of revealing the HUD again.
            if (hasHud)
            {
                _ = manager.SetRootAsync(HudScreenId);
            }
        }

        const string HudScreenId = ScreenIds.ItemHud;
    }
}
