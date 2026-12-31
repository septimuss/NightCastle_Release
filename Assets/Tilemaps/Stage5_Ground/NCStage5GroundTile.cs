using UnityEngine;
using UnityEngine.Tilemaps;

namespace NightCastle.Ground
{
    // All graphics use the original cell pivot. The 8 px bleed is visual only.
    public sealed class NCStage5GroundTile : Tile
    {
        [SerializeField, HideInInspector] private int slot = -1;
        [SerializeField, HideInInspector] private Sprite[] variants = null;

        private static int Mod(int x, int m) => (x % m + m) % m;
        private static int Pick(int x, int y, int count)
        {
            unchecked
            {
                uint h = (uint)x * 0x9e3779b9u + (uint)y * 0x85ebca6bu + 0x13147u;
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return (int)((h ^ (h >> 16)) % (uint)count);
            }
        }

        private int Select(int x, int y, int count)
        {
            // Adjacent cells sample adjacent parts of the same continuous strip.
            if (slot == 1 || slot == 9) return Mod(x + Pick(9, y, count), count);
            if (slot == 4 || slot == 6) return Mod(-y + Pick(x, 4, count), count);
            if (slot == 5) return Mod(x, 4) + 4 * Mod(-y, 2);
            return Pick(x, y, count);
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            tileData.sprite = ArtAt(position);
        }

        internal Sprite ArtAt(Vector3Int position)
        {
            if (variants == null || variants.Length == 0) return sprite;
            int i = Select(position.x, position.y, variants.Length);
            return (uint)i < (uint)variants.Length && variants[i] != null ? variants[i] : sprite;
        }
    }
}
