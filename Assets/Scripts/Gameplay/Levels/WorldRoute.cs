using System;
using BlindDelivery.Core.Levels;
using BlindDelivery.Gameplay.Levels;
using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Runtime routing over authored WorldData assets (GDD §6). Worlds are ordered by their star
    /// gate; the next level is the next id in the current world, then the first id of the next
    /// world. The tutorial route remains the fallback for saves with no world assets.
    /// </summary>
    public static class WorldRoute
    {
        public const string WorldsResourceFolder = "Worlds";

        public static string Next(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return null;

            WorldData[] worlds = SortedWorlds();

            for (int i = 0; i < worlds.Length; i++)
            {
                WorldData world = worlds[i];
                for (int j = 0; j < world.LevelIds.Count; j++)
                {
                    if (world.LevelIds[j] != levelId) continue;
                    if (j + 1 < world.LevelIds.Count) return world.LevelIds[j + 1];
                    if (i + 1 < worlds.Length && worlds[i + 1].LevelIds.Count > 0)
                    {
                        return worlds[i + 1].LevelIds[0];
                    }
                }
            }

            return TutorialRoute.Next(levelId);
        }

        /// <summary>The world that owns a level id, or null for legacy/unassigned levels.</summary>
        public static WorldData WorldFor(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return null;
            foreach (WorldData world in SortedWorlds())
            {
                for (int i = 0; i < world.LevelIds.Count; i++)
                {
                    if (world.LevelIds[i] == levelId) return world;
                }
            }

            return null;
        }

        static WorldData[] SortedWorlds()
        {
            WorldData[] worlds = Resources.LoadAll<WorldData>(WorldsResourceFolder);
            Array.Sort(worlds, (left, right) =>
            {
                int byStars = left.RequiredStars.CompareTo(right.RequiredStars);
                return byStars != 0 ? byStars : string.CompareOrdinal(left.Id, right.Id);
            });
            return worlds;
        }
    }
}
