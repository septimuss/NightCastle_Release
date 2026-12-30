using UnityEngine;
using UnityEngine.Tilemaps;

namespace NightCastle.Ground
{
    // No scene component, global random state or per-frame update.
    // Serialized fields are populated only by the Stage 4 Ground installer.
    public sealed class NCStage4GroundTile : Tile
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

        private static bool Face(TileBase t) => t is NCStage4GroundTile g && (g.slot == 2 || g.slot == 3);

        // Paired rows share the same decorative key even at negative coordinates.
        private static int FaceKey(int x, int y)
        {
            int u = x + Pick(9, y, 11);
            int phase = Mod(u, 11);
            int group = (u - phase) / 11;
            if (phase == 0) return 12 + Pick(group, y, 2);
            if (phase == 1 && Pick(group, y + 31, 3) == 0) return 12;
            if (phase == 5 + Pick(group, y + 1, 3)) return 14 + Pick(group, y + 7, 2);
            return 2 * Pick(x, y, 6) + (x & 1);
        }

        private int Select(Vector3Int pos, ITilemap map)
        {
            int x = pos.x, y = pos.y;
            if (slot == 8) return 2 * Pick(x, y, 8) + (x & 1);
            if (slot == 10) return Pick(x, y, 8);
            TileBase above = map.GetTile(pos + Vector3Int.up);
            if (slot == 6) return (above == null ? 0 : 4) + Pick(x, y, 4);
            if (slot == 11 || slot == 12)
            {
                if (above == null) return 15;
                // Both halves always sample the same height in the column.
                int phase = Mod(-y, 13);
                return phase < 9 ? phase : 9 + Pick(4, y, 6);
            }
            if (slot == 2 || slot == 3)
            {
                bool lower = Face(above);
                if (!lower && !Face(map.GetTile(pos + Vector3Int.down))) return 48 + Pick(x,y,16);
                int key = FaceKey(x, lower ? y + 1 : y);
                if (!lower) return key;
                // The existing maps mirror the lower row. Only compensate the artwork.
                return (map.GetTransformMatrix(pos).m11 < 0f ? 16 : 32) + key;
            }
            return -1;
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            if (tilemap == null || variants == null || variants.Length == 0) return;
            int i = Select(position, tilemap);
            if (i >= 0 && i < variants.Length && variants[i] != null) tileData.sprite = variants[i];
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);
            if (tilemap.GetTile(position + Vector3Int.up) is NCStage4GroundTile)
                tilemap.RefreshTile(position + Vector3Int.up);
            if (tilemap.GetTile(position + Vector3Int.down) is NCStage4GroundTile)
                tilemap.RefreshTile(position + Vector3Int.down);
        }
    }
}
