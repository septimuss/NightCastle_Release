using UnityEngine;
using UnityEngine.Tilemaps;

namespace NightCastle.Ground
{
    // Plain C and the edge upgrade share the original 16-pixel coordinate system.
    public sealed class NCStage2GroundTile : Tile
    {
        internal const int Count = 60;
        [SerializeField, HideInInspector] private Sprite[] variants = null;
        [SerializeField, HideInInspector] private Sprite[] edges = null;
        [SerializeField, HideInInspector] private int edgeSlot = -1;

        internal static int Index(Vector3Int p)
        {
            int row = (12 - p.y % 12) % 12;
            int column = (p.x % 20 + 20 + 5 * (row / 3)) % 20;
            return 20 * (row % 3) + column;
        }

        // The seven exposure combinations are encoded as left=1, right=2, bottom=4.
        // A different tile (including a slope) in the same map still closes that side.
        // The old 16x16 sprite is the fallback on enclosed cells and on C 1.0 assets.
        internal static Sprite Exposed(Sprite[] images, int slot, int key, Vector3Int p, ITilemap map, bool rule)
        {
            if (images == null || images.Length == 0 || map == null || slot < 0) return null;
            if (!rule)
            {
                var matrix = map.GetTransformMatrix(p);
                if (matrix.m00 < .999f || matrix.m11 < .999f) return null;
            }
            bool bottom = map.GetTile(p + Vector3Int.down) == null;
            int offset;
            if (slot == 9 || slot == 10) slot = 1;
            if (slot < 3 || slot >= 15)
            {
                // Restrict sculpting to the six rock rows below intact masonry.
                int part = slot % 3;
                bool side = part == 0 ? map.GetTile(p + Vector3Int.left) == null :
                    part == 2 && map.GetTile(p + Vector3Int.right) == null;
                if (!side && !bottom) return null;
                offset = part == 1 ? 0 : (side ? 1 : 0) + (bottom ? 2 : 0) - 1;
                if (rule) offset += part == 0 ? 7 : part == 1 ? 10 : 11;
            }
            else
            {
                int mask = (map.GetTile(p + Vector3Int.left) == null ? 1 : 0)
                         | (map.GetTile(p + Vector3Int.right) == null ? 2 : 0)
                         | (bottom ? 4 : 0);
                if (mask == 0) return null;
                offset = mask - 1;
            }
            int index = offset * Count + key;
            return (uint)index < (uint)images.Length ? images[index] : null;
        }

        internal static void RefreshExposures(Vector3Int p, ITilemap map)
        {
            map.RefreshTile(p + Vector3Int.left);
            map.RefreshTile(p + Vector3Int.right);
            map.RefreshTile(p + Vector3Int.up);
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);
            if (edges != null && edges.Length != 0 && tilemap != null) RefreshExposures(position, tilemap);
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            if (variants == null || variants.Length != Count) return;
            int key = Index(position);
            Sprite image = Exposed(edges, edgeSlot, key, position, tilemap, false);
            if (image == null) image = variants[key];
            if (image != null) tileData.sprite = image;
        }
    }
}
