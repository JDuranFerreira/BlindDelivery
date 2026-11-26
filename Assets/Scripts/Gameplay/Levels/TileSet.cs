using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Authoring data for one platform style: the tile prefabs the generator may choose from and
    /// the ramp prefab used for 45-degree runs. Duplicating a tile prefab is how designers make
    /// corners, middles, edges and zone-specific variants.
    /// </summary>
    [CreateAssetMenu(menuName = "Blind Delivery/Tile Set", fileName = "TileSet")]
    public sealed class TileSet : ScriptableObject
    {
        public GameObject[] surfaceTiles = System.Array.Empty<GameObject>();
        public GameObject[] fillerTiles = System.Array.Empty<GameObject>();
        public GameObject rampPrefab;
    }
}
