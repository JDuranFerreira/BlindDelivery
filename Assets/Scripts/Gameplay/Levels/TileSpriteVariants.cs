using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Holds the designer-authored sprite variants for one tile prefab. The generator never
    /// touches placement through this list; it only asks this component to bake one sprite at
    /// build time. An empty list keeps the prefab's default sprite.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileSpriteVariants : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        public Sprite[] variants = System.Array.Empty<Sprite>();

        public void Apply(int x, int y, int seed)
        {
            if (variants == null || variants.Length == 0) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) return;

            unchecked
            {
                int hash = seed * 397 ^ x * 31 ^ y * 17;
                int index = ((hash % variants.Length) + variants.Length) % variants.Length;
                spriteRenderer.sprite = variants[index];
            }
        }
    }
}
