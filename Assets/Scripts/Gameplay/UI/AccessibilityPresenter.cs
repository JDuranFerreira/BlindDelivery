using System.Collections.Generic;
using BlindDelivery.Core.Events;
using BlindDelivery.Core.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Applies accessibility settings to one UI Toolkit document. High contrast and colour palettes
    /// are USS classes on the document root; text scale multiplies each label's measured base size.
    /// Kept outside the settings screen so the HUD and overlays pick up changes without a reload.
    /// </summary>
    public sealed class AccessibilityPresenter : MonoBehaviour, ISceneServiceConsumer
    {
        [SerializeField] UIDocument document;

        ISettingsService settings;
        IEventBus bus;
        readonly Dictionary<Label, float> baseFontSizes = new Dictionary<Label, float>();
        bool applied;
        bool lastContrast;
        bool lastAssist;
        float lastScale = -1f;
        ColorBlindPalette lastPalette = ColorBlindPalette.None;

        public void Configure(SceneServiceBundle services)
        {
            if (bus != null) bus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            settings = services.Settings;
            bus = services.Events;
            if (bus != null) bus.Subscribe<SettingsChanged>(OnSettingsChanged);
            applied = false;
        }

        void OnEnable()
        {
            if (document == null) document = GetComponent<UIDocument>();
            applied = false;
        }

        void OnDisable()
        {
            if (bus != null) bus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        void OnSettingsChanged(SettingsChanged changed)
        {
            if (settings != null && document != null) Apply();
        }

        void Update()
        {
            if (settings == null || document == null || document.rootVisualElement == null) return;

            bool changed = !applied || lastContrast != settings.HighContrast ||
                lastAssist != settings.AssistMode || lastScale != settings.TextScale ||
                lastPalette != settings.ColorBlindPalette;
            if (changed) Apply();
        }

        void Apply()
        {
            VisualElement root = document.rootVisualElement;
            root.EnableInClassList("a11y-contrast", settings.HighContrast);
            root.EnableInClassList("a11y-assist", settings.AssistMode);
            root.EnableInClassList("a11y-deuteranope", settings.ColorBlindPalette == ColorBlindPalette.Deuteranope);
            root.EnableInClassList("a11y-protanope", settings.ColorBlindPalette == ColorBlindPalette.Protanope);
            root.EnableInClassList("a11y-tritanope", settings.ColorBlindPalette == ColorBlindPalette.Tritanope);

            bool allResolved = true;
            foreach (Label label in root.Query<Label>().ToList())
            {
                if (!baseFontSizes.TryGetValue(label, out float baseSize))
                {
                    float measured = label.resolvedStyle.fontSize;
                    if (measured <= 0f)
                    {
                        allResolved = false;
                        continue;
                    }
                    baseFontSizes[label] = measured;
                    baseSize = measured;
                }
                label.style.fontSize = baseSize * settings.TextScale;
            }

            applied = allResolved;
            lastContrast = settings.HighContrast;
            lastAssist = settings.AssistMode;
            lastScale = settings.TextScale;
            lastPalette = settings.ColorBlindPalette;
        }
    }
}
