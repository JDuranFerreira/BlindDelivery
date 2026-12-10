using System.Globalization;
using BlindDelivery.Core.Scoring;

namespace BlindDelivery.Core.UI
{
    /// <summary>
    /// Every string shown on the end-of-run screen, derived from the pure result values. Keeping
    /// this in Core (no UnityEngine dependency) makes the presentation contract testable without
    /// a scene; the view only assigns the returned text (GDD §5).
    /// </summary>
    public readonly struct ResultPresentation
    {
        ResultPresentation(string title, string status, string bonus, string score, string time, string best)
        {
            Title = title;
            Status = status;
            Bonus = bonus;
            Score = score;
            Time = time;
            Best = best;
        }

        public string Title { get; }
        public string Status { get; }
        public string Bonus { get; }
        public string Score { get; }
        public string Time { get; }
        public string Best { get; }

        public static ResultPresentation Create(
            StarResult result, int score, float elapsedSeconds, float bestSeconds)
        {
            string status = result.Failed ? "No crates reached the door" : result.Rating;
            string bonus = result.PlusPlus
                ? "++ GOLD BONUS"
                : result.BonusStars > 0 ? "+ GOLD BONUS" : string.Empty;

            return new ResultPresentation(
                result.Failed ? "RUN FAILED" : "DELIVERED",
                status,
                bonus,
                "Score  " + score,
                "Time  " + FormatSeconds(elapsedSeconds),
                "Best  " + (bestSeconds > 0f ? FormatSeconds(bestSeconds) : "-"));
        }

        internal static string FormatSeconds(float seconds)
            => seconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
    }
}
