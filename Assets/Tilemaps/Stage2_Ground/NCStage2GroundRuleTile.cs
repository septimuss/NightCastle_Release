using UnityEngine;
using UnityEngine.Tilemaps;

namespace NightCastle.Ground
{
    public sealed class NCStage2GroundRuleTile : UnityEngine.RuleTile
    {
        [SerializeField, HideInInspector] private Sprite[] variants = null;
        [SerializeField, HideInInspector] private Sprite[] edges = null;

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);
            if (edges != null && edges.Length != 0 && tilemap != null)
                NCStage2GroundTile.RefreshExposures(position, tilemap);
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            const int count = NCStage2GroundTile.Count;
            if (tileData.sprite == null || variants == null || variants.Length != 13 * count) return;
            // All thirteen rules and the fallback retain the original collider, flags and prefab.
            for (int i = 0; i < m_TilingRules.Count; ++i)
            {
                var r = m_TilingRules[i];
                if (r.m_Sprites == null || r.m_Sprites.Length != 1 || r.m_Sprites[0] != tileData.sprite) continue;
                if (r.m_Id < 0 || r.m_Id >= 13) return;
                int key = NCStage2GroundTile.Index(position);
                Sprite image = NCStage2GroundTile.Exposed(edges, r.m_Id, key, position, tilemap, true);
                if (image == null) image = variants[r.m_Id * count + key];
                if (image != null) tileData.sprite = image;
                return;
            }
        }
    }
}
