using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Applies the world's authored background sprite to the level instance after the host loads
    /// it. The level prefab keeps its default background, so levels still look right in isolation;
    /// only the owning WorldData decides what the player sees at runtime.
    /// </summary>
    public static class WorldBackgroundPresenter
    {
        public const string BackgroundObjectName = "Background";

        /// <summary>True when a world background was found and applied.</summary>
        public static bool Apply(GameObject levelInstance, string levelId)
        {
            if (levelInstance == null) return false;

            WorldData world = WorldRoute.WorldFor(levelId);
            if (world == null || world.BackgroundSprite == null) return false;

            SpriteRenderer[] renderers = levelInstance.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name != BackgroundObjectName) continue;
                renderers[i].sprite = world.BackgroundSprite;
                renderers[i].color = Color.white;
                return true;
            }

            return false;
        }
    }
}
