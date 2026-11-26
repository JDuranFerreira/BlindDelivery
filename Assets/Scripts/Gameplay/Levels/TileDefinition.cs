using BlindDelivery.Core.Levels;
using UnityEngine;
using UnityEngine.Serialization;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>Authoring-side rule: designers pick tile prefabs, not opaque id strings.</summary>
    [System.Serializable]
    public sealed class PrefabSideRule
    {
        public TileSideRuleKind Kind = TileSideRuleKind.Any;
        [FormerlySerializedAs("forbidden")]
        public GameObject[] allowed = System.Array.Empty<GameObject>();

        // Legacy id list from before rules became prefab-based. Under Except it is now read as
        // an allow-list of ids, matching the semantic change on TileSideRule.
        [HideInInspector] public string[] ForbiddenIds = System.Array.Empty<string>();

        public static PrefabSideRule Any() => new PrefabSideRule { Kind = TileSideRuleKind.Any };
        public static PrefabSideRule None() => new PrefabSideRule { Kind = TileSideRuleKind.None };
        public static PrefabSideRule Except(params GameObject[] prefabs) => new PrefabSideRule
        {
            Kind = TileSideRuleKind.Except,
            allowed = prefabs ?? System.Array.Empty<GameObject>(),
        };
    }

    /// <summary>
    /// Per-tile authoring data. Identity is the prefab, never the sprite: changing or randomising
    /// a sprite must not change which tile is selected. Rules are checked on all four sides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileDefinition : MonoBehaviour
    {
        public string id;
        public bool isFiller;
        public PrefabSideRule left = PrefabSideRule.Any();
        public PrefabSideRule right = PrefabSideRule.Any();
        public PrefabSideRule up = PrefabSideRule.Any();
        public PrefabSideRule down = PrefabSideRule.Any();

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        /// <summary>Resolves authored prefab references into Core tile ids at build time.</summary>
        public TileDefinitionData ToData(System.Func<GameObject, string> idOf)
        {
            if (idOf == null) throw new System.ArgumentNullException(nameof(idOf));
            return new TileDefinitionData
            {
                Id = Id,
                IsFiller = isFiller,
                Left = Convert(left, idOf),
                Right = Convert(right, idOf),
                Up = Convert(up, idOf),
                Down = Convert(down, idOf),
            };
        }

        static TileSideRule Convert(PrefabSideRule source, System.Func<GameObject, string> idOf)
        {
            if (source == null) return TileSideRule.Any();
            var ids = new System.Collections.Generic.List<string>();
            if (source.allowed != null)
            {
                foreach (GameObject prefab in source.allowed)
                {
                    if (prefab == null) continue;
                    string id = idOf(prefab);
                    if (!string.IsNullOrEmpty(id)) ids.Add(id);
                }
            }
            return new TileSideRule { Kind = source.Kind, AllowedIds = ids.ToArray() };
        }

        void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
        }
    }
}
