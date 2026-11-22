using System;
using System.Collections.Generic;
using BlindDelivery.Core.Levels;
using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// One authored world (GDD §6): ordered level ids, the mechanic the world introduces and the
    /// star total that gates it. Design-only data; progression reads the pure WorldConfig.
    /// </summary>
    [CreateAssetMenu(menuName = "Blind Delivery/World Data", fileName = "WorldData")]
    public sealed class WorldData : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] string newMechanics;
        [SerializeField] Sprite backgroundSprite;
        [SerializeField, Min(0)] int requiredStars;
        [SerializeField] string[] levelIds = Array.Empty<string>();

        public string Id => id;
        public string DisplayName => displayName;
        public string NewMechanics => newMechanics;
        public Sprite BackgroundSprite => backgroundSprite;
        public int RequiredStars => requiredStars;
        public IReadOnlyList<string> LevelIds => levelIds;

        public WorldConfig ToConfig() => new WorldConfig(id, displayName, newMechanics, requiredStars, levelIds);

        public static WorldData Create(string worldId, string title, string mechanics, int stars,
            params string[] levels)
            => Create(worldId, title, mechanics, stars, null, levels);

        public static WorldData Create(string worldId, string title, string mechanics, int stars,
            Sprite background, params string[] levels)
        {
            WorldData data = CreateInstance<WorldData>();
            data.id = worldId;
            data.displayName = title;
            data.newMechanics = mechanics;
            data.backgroundSprite = background;
            data.requiredStars = stars;
            data.levelIds = levels ?? Array.Empty<string>();
            return data;
        }
    }
}
