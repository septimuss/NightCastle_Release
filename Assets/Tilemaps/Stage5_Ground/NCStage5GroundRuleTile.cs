using UnityEngine;
using UnityEngine.Tilemaps;

namespace NightCastle.Ground
{
    // Leave the original rule order, transforms, prefab and collider selection to RuleTile.
    public sealed class NCStage5GroundRuleTile : UnityEngine.RuleTile
    {
        [SerializeField, HideInInspector] private NCStage5GroundTile[] sourceTiles = null;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            if (sourceTiles == null || tileData.sprite == null) return;
            foreach (var tile in sourceTiles)
            {
                if (tile == null || tile.sprite != tileData.sprite) continue;
                tileData.sprite = tile.ArtAt(position);
                return;
            }
        }
    }
}
