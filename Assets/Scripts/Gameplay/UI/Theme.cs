using UnityEngine;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Single source of truth for the game's tuned visual identity. Edit this asset in the
    /// Inspector instead of touching USS literals or C# code: fonts, panel colour, accent
    /// colour, text colour and base type size all flow into the runtime views from here.
    /// </summary>
    [CreateAssetMenu(menuName = "Blind Delivery/Theme", fileName = "Theme")]
    public sealed class Theme : ScriptableObject
    {
        [Header("Font")]
        [Tooltip("Pixel font applied to every screen's text elements.")]
        public Font pixelFont;

        [Header("Colours")]
        [Tooltip("Opaque backdrop behind full-screen overlays (result, shop, settings).")]
        public Color backdropColor = new Color(0.016f, 0.027f, 0.047f, 1f);

        [Tooltip("Semi-dark panel fill used by HUD, result, settings, shop screens.")]
        public Color panelColor = new Color(0.039f, 0.051f, 0.078f, 0.85f);

        [Tooltip("Primary accent colour for titles, meters and highlights.")]
        public Color accentColor = new Color(0.941f, 0.776f, 0.455f, 1f); // rgb(240,198,116)

        [Tooltip("Primary body text colour.")]
        public Color textColor = new Color(0.886f, 0.918f, 0.957f, 1f); // rgb(226,234,244)

        [Header("Layout")]
        [Tooltip("Base font size in reference pixels (320x480). USS px values scale from this.")]
        public float baseFontSize = 12f;

        [Tooltip("Minimum touch target height in reference pixels.")]
        public int touchTarget = 36;
    }
}
