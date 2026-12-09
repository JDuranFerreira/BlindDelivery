using System;
using System.Collections.Generic;
using BlindDelivery.Core.Balance;

namespace BlindDelivery.Core.Audio
{
    /// <summary>
    /// Stable key-to-cue contract shared by gameplay and the authored AudioLibrary asset. File names
    /// under Assets/Audio are these exact keys, so Tools/generate_audio.py and the editor's
    /// Rebuild Audio Library command stay in sync with the code.
    /// </summary>
    public static class AudioCueKeys
    {
        public const string BeaconPing = "beacon_ping";
        public const string EdgeWarning = "edge_warning";
        public const string CratePickup = "crate_pickup";
        public const string CrateDrop = "crate_drop";
        public const string CrateLost = "crate_lost";
        public const string CrateDelivered = "crate_delivered";

        // Interaction feedback: launches, landings, hazards and speed-changing items.
        public const string LaunchJumpPad = "launch_jumppad";
        public const string LaunchWind = "launch_wind";
        public const string CushionLand = "cushion_land";
        public const string CardboxBreak = "cardbox_break";
        public const string HazardHit = "hazard_hit";
        public const string HazardCrate = "hazard_crate";
        public const string SpeedSlow = "speed_slow";
        public const string SpeedFast = "speed_fast";

        // Run flow: the prep countdown and a failed result need their own voices.
        public const string PrepTick = "prep_tick";
        public const string PrepGo = "prep_go";
        public const string ResultFail = "result_fail";

        public const string AmbientDowntown = "ambient_downtown";
        public const string AmbientIndustrial = "ambient_industrial";
        public const string AmbientMachinery = "ambient_machinery";

        public static readonly string[] Surfaces = { "stone", "wood", "metal", "gravel" };
        public static readonly string[] Speeds = { "slow", "normal", "fast" };
        public static readonly string[] Weights = { "light", "loaded" };

        public static string Footstep(string surface, string speed, string weight)
            => "footstep_" + surface + "_" + speed + "_" + weight;

        public static string Place(ItemType type)
            => "place_" + type.ToString().ToLowerInvariant();

        /// <summary>Every key the library must contain; used by tests and the library builder.</summary>
        public static readonly string[] All = BuildAll();

        static string[] BuildAll()
        {
            var keys = new List<string>();
            foreach (string surface in Surfaces)
            {
                foreach (string speed in Speeds)
                {
                    foreach (string weight in Weights)
                    {
                        keys.Add(Footstep(surface, speed, weight));
                    }
                }
            }

            keys.Add(BeaconPing);
            keys.Add(EdgeWarning);
            keys.Add(CratePickup);
            keys.Add(CrateDrop);
            keys.Add(CrateLost);
            keys.Add(CrateDelivered);
            keys.Add(LaunchJumpPad);
            keys.Add(LaunchWind);
            keys.Add(CushionLand);
            keys.Add(CardboxBreak);
            keys.Add(HazardHit);
            keys.Add(HazardCrate);
            keys.Add(SpeedSlow);
            keys.Add(SpeedFast);
            keys.Add(PrepTick);
            keys.Add(PrepGo);
            keys.Add(ResultFail);
            keys.Add(AmbientDowntown);
            keys.Add(AmbientIndustrial);
            keys.Add(AmbientMachinery);

            foreach (object type in Enum.GetValues(typeof(ItemType)))
            {
                keys.Add(Place((ItemType)type));
            }

            return keys.ToArray();
        }
    }
}
