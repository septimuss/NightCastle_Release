using System.Linq;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

namespace NightCastle.Bible4.Editor
{
    public static class Bible4Check
    {
        [NCCommand("bible4.verify", "Bible", "바이블 4종 리소스 검사", NCTab.Routine, NCAction.Check,
            "프리팹 5개, 시트, 사운드, 링크, 피벗과 정렬 레이어를 검사합니다.", 20, Legacy = "Tools/Night Castle/Verify Bible 4 Resources")]
        public static void Verify() => Check();
        public static bool Check()
        {
            const string root = "Assets/NightCastleBible4/";
            const string images = "Assets/Resources/Images/";
            string[] prefabs = { "Bible_Sanctuary", "Bible_HolySpirit", "Projectile_SpiritStar",
                "Bible_Judgment", "Bible_JudgmentField" };
            int[] counts = { 3, 6, 3, 11, 4 };
            int[] extras = { 5, 0, 0, 3, 0 };
            int errors = 0;
            void Fail(string msg) { errors++; Debug.LogError("[Bible4] " + msg); }
            foreach (string layer in new[] { "SummonFX", "FX" })
                if (!SortingLayer.layers.Any(l => l.name == layer)) Fail("Missing layer " + layer);
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[]{ images + "Bible4" })
                .Select(AssetDatabase.GUIDToAssetPath).Concat(new[]{images+"Item/item_bible_extra.png"});
            if (paths.Count()!=12) Fail("Expected 12 PNGs");
            if (AssetDatabase.FindAssets("t:AudioClip",new[]{root+"Audio"}).Length!=5) Fail("Expected 5 audio clips");
            var links = AssetDatabase.LoadAssetAtPath<Bible4Links>("Assets/Resources/Bible4Links.asset");
            if (!links || !links.settings || !links.settings.Valid || !links.graceIcon ||
                links.graceIcon.name!="item_bible_grace") Fail("Check Bible4Links or HolySpiritSettings");
            int total = 0;
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.filterMode != FilterMode.Point ||
                    importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
                    Fail("Texture settings " + path);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                if (sprites.Length == 0) Fail("Missing slices " + path);
                foreach (Sprite sprite in sprites)
                {
                    ++total;
                    bool foot = path.Contains("_seal.") || path.Contains("_cross.") ||
                                path.Contains("_afterglow.") || path.Contains("_base.");
                    var pivot = new Vector2(sprite.rect.width / 2f, foot ? 0f : sprite.rect.height / 2f);
                    if (sprite.pixelsPerUnit != 16 || sprite.pivot != pivot) Fail("Pivot / PPU " + sprite.name);
                }
            }
            if (total != 39) Fail("Expected 39 sprites, got " + total);
            for (int i = 0; i < prefabs.Length; i++)
            {
                string path = root + "Prefabs/" + prefabs[i] + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var view = prefab == null ? null : prefab.GetComponent<BibleEffectView>();
                if (links && new[]{links.sanctuary,links.spirit,links.star,links.judgment,links.field}[i]!=view)
                    Fail("Link mismatch " + path);
                if (view == null || view.playOnEnable || view.autoCountdown ||
                    (i==0 && !view.GetComponent<SanctuaryZone>()) ||
                    (i==2 && !view.GetComponent<ProjectileController>()) || (int)view.effect != i || view.main == null || view.main.sprite == null ||
                    view.frames == null || view.frames.Length != counts[i] || view.frames.Any(s => s == null) ||
                    view.extra == null || view.extra.Length != extras[i] || view.extra.Any(s => s == null) ||
                    (extras[i] > 0 && (view.accent == null || view.secondary == null)) ||
                    (i == 0 && (view.flash == null || view.GetComponent<CircleCollider2D>() == null)) ||
                    (i == 1 && (view.leftMuzzle == null || view.rightMuzzle == null)) ||
                    (i != 2 && i != 4 && view.cue == null)) Fail("Check references " + path);
            }
            if (errors == 0) Debug.Log("[Bible4] OK. 39 sprites, 5 prefabs and their audio references.");
            return errors==0;
        }
    }
}
