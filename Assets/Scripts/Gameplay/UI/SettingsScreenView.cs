using BlindDelivery.Core.Settings;
using BlindDelivery.Core.UI;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Player-facing accessibility screen. It is a pure adapter over ISettingsService: every
    /// control writes through a typed setter, so persistence and change events stay in SettingsService.
    /// </summary>
    public sealed class SettingsScreenView : ToolkitScreenView
    {
        ISettingsService settings;
        bool suppressCallbacks;

        protected override void Bind(VisualElement root)
        {
            // The screen starts hidden; UIManager.PushAsync removes this class via ShowAsync.
            Root?.AddToClassList("screen-hidden");

            if (AppBootstrap.Instance != null)
                AppBootstrap.Instance.Services.TryGet<ISettingsService>(out settings);

            if (settings == null)
                Debug.LogError("[SettingsScreenView] ISettingsService is not registered.", this);

            Toggle hapticOnly = Find<Toggle>("HapticOnly");
            Toggle highContrast = Find<Toggle>("HighContrast");
            Toggle assistMode = Find<Toggle>("AssistMode");
            Slider hapticIntensity = Find<Slider>("HapticIntensity");
            Slider textScale = Find<Slider>("TextScale");
            DropdownField palette = Find<DropdownField>("ColorBlind");

            if (palette != null)
            {
                palette.choices.Clear();
                foreach (string name in System.Enum.GetNames(typeof(ColorBlindPalette))) palette.choices.Add(name);
            }

            if (hapticOnly != null) hapticOnly.RegisterValueChangedCallback(e => Write(() => settings.HapticOnlyMode = e.newValue));
            if (highContrast != null) highContrast.RegisterValueChangedCallback(e => Write(() => settings.HighContrast = e.newValue));
            if (assistMode != null) assistMode.RegisterValueChangedCallback(e => Write(() => settings.AssistMode = e.newValue));
            if (hapticIntensity != null) hapticIntensity.RegisterValueChangedCallback(e => Write(() => settings.HapticIntensity = e.newValue));
            if (textScale != null) textScale.RegisterValueChangedCallback(e => Write(() => settings.TextScale = e.newValue));
            if (palette != null) palette.RegisterValueChangedCallback(e => Write(() =>
            {
                int index = palette.choices.IndexOf(e.newValue);
                if (index >= 0) settings.ColorBlindPalette = (ColorBlindPalette)index;
            }));

            Button close = Find<Button>("CloseSettings");
            if (close != null)
            {
                close.clicked += () =>
                {
                    if (AppBootstrap.Instance != null &&
                        AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
                    {
                        _ = ui.CloseTopAsync();
                    }
                };
            }

            SyncFromSettings(hapticOnly, highContrast, assistMode, hapticIntensity, textScale, palette);
        }

        void Write(System.Action change)
        {
            if (suppressCallbacks || settings == null) return;
            change();
        }

        void SyncFromSettings(Toggle hapticOnly, Toggle highContrast, Toggle assistMode,
            Slider hapticIntensity, Slider textScale, DropdownField palette)
        {
            if (settings == null) return;

            suppressCallbacks = true;
            if (hapticOnly != null) hapticOnly.SetValueWithoutNotify(settings.HapticOnlyMode);
            if (highContrast != null) highContrast.SetValueWithoutNotify(settings.HighContrast);
            if (assistMode != null) assistMode.SetValueWithoutNotify(settings.AssistMode);
            if (hapticIntensity != null) hapticIntensity.SetValueWithoutNotify(settings.HapticIntensity);
            if (textScale != null) textScale.SetValueWithoutNotify(settings.TextScale);
            if (palette != null && palette.choices.Count > 0)
            {
                int index = Mathf.Clamp((int)settings.ColorBlindPalette, 0, palette.choices.Count - 1);
                palette.SetValueWithoutNotify(palette.choices[index]);
            }
            suppressCallbacks = false;
        }
    }
}
