using System.Globalization;

namespace BlindDelivery.Core.UI
{
    /// <summary>
    /// Pure presentation of the sensory sweep interval shown on the HUD (GDD §8). Engine-free so
    /// EditMode tests can pin the wording and number format without a scene; the view only assigns
    /// the returned strings.
    /// </summary>
    public readonly struct SweepStatus
    {
        SweepStatus(string status, string refresh)
        {
            Status = status;
            Refresh = refresh;
        }

        public string Status { get; }
        public string Refresh { get; }

        public static SweepStatus For(float refreshSeconds)
        {
            return new SweepStatus("ECHO", FormatSeconds(refreshSeconds));
        }

        static string FormatSeconds(float seconds)
            => seconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
    }
}
