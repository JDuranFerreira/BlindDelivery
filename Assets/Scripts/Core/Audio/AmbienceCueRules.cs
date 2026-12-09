using System;

namespace BlindDelivery.Core.Audio
{
    /// <summary>Picks the district ambience loop for a world id; unknown worlds get industrial.</summary>
    public static class AmbienceCueRules
    {
        public static string ForWorld(string worldId)
        {
            string id = worldId ?? string.Empty;
            if (Contains(id, "downtown")) return AudioCueKeys.AmbientDowntown;
            if (Contains(id, "machinery") || Contains(id, "machine")) return AudioCueKeys.AmbientMachinery;
            return AudioCueKeys.AmbientIndustrial;
        }

        static bool Contains(string value, string needle)
            => value.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
