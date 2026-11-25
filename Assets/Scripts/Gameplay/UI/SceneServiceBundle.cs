using BlindDelivery.Core.Events;
using BlindDelivery.Core.Run;
using BlindDelivery.Core.Save;
using BlindDelivery.Core.Scenes;
using BlindDelivery.Core.Settings;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Services.UI;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// The services a loaded scene needs, resolved once by the composition adapter. Views receive
    /// this bundle through their interface instead of pulling from a global singleton.
    /// </summary>
    public sealed class SceneServiceBundle
    {
        public UIManager UI { get; }
        public IUpgradeService Upgrades { get; }
        public ISettingsService Settings { get; }
        public IEventBus Events { get; }
        public ISceneLoader Scenes { get; }
        public ISaveService Save { get; }
        public LevelHost RunReset { get; }
        public RunContextProvider Runs { get; }

        public SceneServiceBundle(
            UIManager ui,
            IUpgradeService upgrades,
            ISettingsService settings,
            IEventBus events,
            ISceneLoader scenes,
            ISaveService save,
            LevelHost runReset,
            RunContextProvider runs)
        {
            UI = ui;
            Upgrades = upgrades;
            Settings = settings;
            Events = events;
            Scenes = scenes;
            Save = save;
            RunReset = runReset;
            Runs = runs;
        }
    }

    /// <summary>Implemented by scene components that need composed services.</summary>
    public interface ISceneServiceConsumer
    {
        void Configure(SceneServiceBundle services);
    }
}
