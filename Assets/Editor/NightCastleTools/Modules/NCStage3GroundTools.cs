// Night Castle / Stage 3 Ground 1.0.0  ·  Unity 6000.3
// Editor only. No scene is opened, saved or repainted with different TileBase assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NightCastle.Tooling;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using TileAsset = UnityEngine.Tilemaps.Tile;
using static NightCastle.EditorTools.NCStage3GroundData;

namespace NightCastle.EditorTools
{
    // The write targets are fixed. Archive names are never used as filesystem paths.
    internal sealed class NCStage3GroundData
    {
        internal const string Folder = "Assets/Tilemaps/Stage3_Ground/";
        internal const string Rule = Folder + "Stage3_Ground_RuleTile.asset";
        internal const string Sheet = "Assets/Resources/Images/Environment/Tile/tile_stage3_ground.png";
        internal const string Atlas = Folder + "NCStage3GroundVariants.png";
        internal const string RuleGuid = "1c0bf693b8be9cc42936739a3a52deb7";
        internal const string SheetGuid = "2af2479cdfd6a8345a4a84db13131a8b";
        internal const string AtlasGuid = "b46e5d8becf0543a94c77f58bfa83d3f";
        internal const string Pack = "Assets/Editor/NightCastleTools/Modules/NCStage3GroundPack.bytes";
        const string PackHash = "8a245e47d4e0c3bfc2174812cc473734e76dd038d82d0a800e7cd3663fda4d2e";
        const string RuleMetaHash = "6a981fea03b131962eb4e4dc8902d445b74d3ac135bea75752b12ceff142f02b";
        const string SheetMetaHash = "c3080d0a6770eb0086ef8925648db0867d658fe01a6c5ef2e84ddfd2545de248";
        const string BackupRoot = "Library/NightCastle/Stage3Ground/1.0.0/";
        internal const string RandomGuid = "52f942ca9511f354a8efbf325740f4ab";
        internal static readonly string[] TileGuids = {
            "6f97ea54068d53849a9a672a05deaf9a",
            "cbbd1e22d36842645a7991e232ec3476",
            "0bef368c13de00241b0262421ccba1fd",
            "06df49e803df41f4cb667c359d157671",
            "27728a65986149f4fb0e0b1d93e1f6b6",
            "8d575edbc29c0834cb9d1b5f15bf3248",
            "1691ee2a589eb544fbd28d936d2d9f6b",
            "6ff1d3d612aa1744e9d0de20991d3a83",
            "511ab46ab6a9f15428ba7898413f7bd0",
            "8ff8ee74e7c473747bf164669240e260",
            "6f6b1d038f3d0c14491b7399054b1755",
            "f9dfd07cacf23f544a170b8c64718122",
            "e24120907bc2fd64a826ab954302e4aa",
            "761e1aab453e3e94a9aa7bac0b359033",
            "923d3307732702244a9084293697d9ff",
            "abdd2c04406d5c44c912dd5e0f249524",
            "9614d6900779fdb4ebec51e3d35962f1",
            "a54be5d88e778e2428daf36029e28a14",
            "cb877487a438b2449b441695d68aef44",
            "d5188e91788fd5d44a3818665beb4f29"
        };
        internal static readonly int[] Flat = Enumerable.Range(0, 20).Where(i => i != 3 && i != 7 && i != 14 && i != 15).ToArray();
        internal static string PathFor(int i) => Folder + "tile_stage3_ground_" + i + ".asset";
        static readonly string[] Paths = new[] { Sheet, Rule }.Concat(Flat.Select(PathFor))
            .Concat(new[] { Atlas, Atlas + ".meta" }).ToArray();
        static readonly string[] Entries = new[] { "original.png", "original.asset", "base.png", "v1.asset", "atlas.png", "atlas.png.meta" }
            .Concat(Flat.SelectMany(i => new[] { "tile_" + i + ".asset", "manual_" + i + ".asset" })).ToArray();
        static readonly UTF8Encoding Text = new UTF8Encoding(false, true);
        readonly Dictionary<string, byte[]> payload = new Dictionary<string, byte[]>();
        readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
        internal readonly bool Installed, HasAtlas;
        const string TagArt = "[NC Tools] 수동 편집 유지 · ";

        internal static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("[Stage 3 Ground] " + error);
        }
        static string Hash(byte[] b)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
        }
        static string Canon(byte[] b) => Text.GetString(b).TrimStart('\uFEFF').Replace("\r\n", "\n");
        static byte[] LocalText(byte[] data, byte[] previous)
        {
            string format = Text.GetString(previous);
            Require(!format.Contains("\r\n") || !format.Replace("\r\n", "").Contains("\n"),
                "줄바꿈 형식이 섞인 원본은 보호합니다. 저장된 타일 파일을 확인하세요.");
            string s = Canon(data);
            if (format.Contains("\r\n")) s = s.Replace("\n", "\r\n");
            return Text.GetBytes((format.Length > 0 && format[0] == '\uFEFF' ? "\uFEFF" : "") + s);
        }
        static byte[] Read(string path, bool optional = false)
        {
            Require(!Directory.Exists(path), "파일 위치에 폴더가 있습니다 · " + path);
            if (optional && !File.Exists(path)) return null;
            Require(File.Exists(path), "파일이 없습니다 · " + path);
            var attr = File.GetAttributes(path);
            Require((attr & FileAttributes.ReparsePoint) == 0, "링크 대상은 수정하지 않습니다 · " + path);
            Require(new FileInfo(path).Length < 2097152L, "예상한 크기 초과 · " + path);
            var b = File.ReadAllBytes(path);
            Require(b.Length > 0 && !(b.Length < 1024 && Encoding.ASCII.GetString(b).Contains("git-lfs.github.com/spec")),
                "실파일이 없습니다. Git LFS 파일을 확인하세요 · " + path);
            return b;
        }
        static bool Same(byte[] a, byte[] b) => a == b || (a != null && b != null && a.SequenceEqual(b));
        static readonly int[] Slopes = { 3, 7, 14, 15 };
        static readonly string[] SlopeHashes = {
            "a1b889adb68f8b53bc03d5267e37b6383bd508a991cc24c87e5b82f7fd7d80d6",
            "572b42fc019dda5df95d3946a03e8de879b30f88c5d6e98929f2adc61c1d10d3",
            "76d8d18f17f5e8f7058247b8ea40f0e7c596713849859ab9a7a02059deda328b",
            "a1475a0748f2680e3939b698f03b2e9a77c52a88ddaab39c95b4275d9975c9d8"
        };
        static void CheckMetas()
        {
            for (int i = 0; i < Slopes.Length; i++)
            {
                string p = PathFor(Slopes[i]);
                Require(Hash(Text.GetBytes(Canon(Read(p)))) == SlopeHashes[i], "경사 타일 설정 변경 · " + p);
            }
            foreach (string p in new[] { Sheet, Rule })
                Require(Hash(Text.GetBytes(Canon(Read(p + ".meta")))) == (p == Rule ? RuleMetaHash : SheetMetaHash),
                    "메타데이터가 기준본과 다릅니다 · " + p + ".meta");
        }
        internal NCStage3GroundData()
        {
            byte[] pack = Read(Pack);
            Require(Hash(pack) == PackHash, "패키지 버전 또는 내용 불일치 · " + Pack);
            using (var zip = new ZipArchive(new MemoryStream(pack), ZipArchiveMode.Read))
            {
                Require(zip.Entries.Count == Entries.Length, "패키지 항목 수 불일치 · " + Pack);
                foreach (var name in Entries)
                {
                    var e = zip.GetEntry(name);
                    Require(e != null && e.Length > 0 && e.Length < 2097152L, "패키지 항목 누락 · " + name);
                    using (var stream = e.Open())
                    using (var b = new MemoryStream()) { stream.CopyTo(b); payload.Add(name, b.ToArray()); }
                }
            }
            CheckMetas();
            foreach (var path in Paths) before.Add(path, Read(path, path == Atlas || path == Atlas + ".meta"));
            // Read installation state from the tile definitions, even if the PNG was re-painted.
            Installed = Canon(before[PathFor(Flat[0])]) == Canon(payload["manual_" + Flat[0] + ".asset"]);
            if (!Installed)
                Require(Same(before[Sheet], payload["original.png"]), "설치 전 원본 변경 · " + Sheet);
            else if (!Same(before[Sheet], payload["base.png"]))
            {
                NCManualPng.Validate(Sheet, before[Sheet], payload["base.png"]);
                Debug.Log(TagArt + Sheet);
            }
            Require(Canon(before[Rule]) == Canon(payload[Installed ? "v1.asset" : "original.asset"]),
                "규칙이 수정되었거나 설치 상태가 다릅니다 · " + Rule);
            foreach (int i in Flat)
            {
                var p = PathFor(i);
                Require(Canon(before[p]) == Canon(payload[(Installed ? "manual_" : "tile_") + i + ".asset"]),
                    "일반 타일이 수정되었거나 버전이 다릅니다 · " + p);
            }
            HasAtlas = before[Atlas] != null || before[Atlas + ".meta"] != null;
            Require(!Installed || HasAtlas, "설치한 변형 시트를 찾을 수 없습니다 · " + Atlas);
            if (HasAtlas)
            {
                if (!Same(before[Atlas], payload["atlas.png"]))
                {
                    NCManualPng.Validate(Atlas, before[Atlas], payload["atlas.png"]);
                    Debug.Log(TagArt + Atlas);
                }
                Require(before[Atlas + ".meta"] != null && Canon(before[Atlas + ".meta"]) == Canon(payload["atlas.png.meta"]),
                    "변형 시트 메타데이터 충돌 · " + Atlas + ".meta");
            }
        }

        static void StoreOnce(string file, byte[] bytes)
        {
            if (!File.Exists(file))
            {
                using (var s = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    s.Write(bytes, 0, bytes.Length);
            }
            Require(Same(File.ReadAllBytes(file), bytes), "백업 검증 실패 · " + file);
        }
        string Snapshot()
        {
            string list = string.Join("\n", Paths.Select(p => (before[p] == null ? "absent" : Hash(before[p])) + "  " + p)) + "\n";
            string dir = BackupRoot + Hash(Text.GetBytes(list)) + "/";
            Directory.CreateDirectory(dir);
            foreach (var p in Paths) if (before[p] != null) StoreOnce(dir + Path.GetFileName(p), before[p]);
            StoreOnce(dir + "files.txt", Text.GetBytes(list));
            return dir;
        }
        static void Put(string path, byte[] bytes, byte[] expected)
        {
            Require(Same(Read(path, true), expected), "작업 중 파일이 변경되었습니다 · " + path);
            if (bytes == null) { File.Delete(path); return; }
            string tmp = path + "." + Guid.NewGuid().ToString("N") + "~";
            try
            {
                File.WriteAllBytes(tmp, bytes);
                Require(Same(File.ReadAllBytes(tmp), bytes), "임시 파일 검사 실패 · " + path);
                if (expected == null) File.Move(tmp, path);
                else File.Replace(tmp, path, null);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        // Safe to repeat after successful install or removal. Reuse a dormant atlas only if both files match.
        internal string Apply(bool install, bool keepAtlas, Action<bool, bool> importAndCheck)
        {
            if (Installed == install) return null;
            bool targetAtlas = install || keepAtlas;
            var after = new Dictionary<string, byte[]>
            {
                [Sheet] = payload[install ? "base.png" : "original.png"],
                [Rule] = LocalText(payload[install ? "v1.asset" : "original.asset"], before[Rule]),
                [Atlas] = targetAtlas ? (before[Atlas] ?? payload["atlas.png"]) : null,
                [Atlas + ".meta"] = targetAtlas ? (before[Atlas + ".meta"] ?? payload["atlas.png.meta"]) : null
            };
            foreach (int i in Flat)
            {
                string p = PathFor(i);
                after[p] = LocalText(payload[(install ? "manual_" : "tile_") + i + ".asset"], before[p]);
            }
            var art = new Dictionary<string, byte[]> { [Sheet] = payload["base.png"], [Atlas] = payload["atlas.png"] };
            if (install) NCManualPng.Offer("Stage3Ground", after, art);
            else NCManualPng.Archive("Stage3Ground", before, art);
            CheckMetas();
            foreach (string path in Paths)
            {
                Require(Same(Read(path, true), before[path]), "작업 중 변경 감지 · " + path);
                if (!Same(after[path], before[path]) && before[path] != null)
                    Require((File.GetAttributes(path) & FileAttributes.ReadOnly) == 0, "읽기 전용 · " + path);
            }
            string dir = Snapshot();
            string[] order = install ? Paths.Reverse().ToArray() : Paths;
            var written = new Stack<string>();
            try
            {
                foreach (string p in order)
                {
                    if (Same(after[p], before[p])) continue;
                    Put(p, after[p], before[p]);
                    written.Push(p);
                }
                importAndCheck(install, targetAtlas);
                var saved = new NCStage3GroundData();
                Require(saved.Installed == install && saved.HasAtlas == targetAtlas, "파일 상태 검증 실패");
                return dir;
            }
            catch (Exception failure)
            {
                var errors = new List<string>();
                foreach (string p in written)
                {
                    try
                    {
                        var now = Read(p, true);
                        if (Same(now, before[p])) continue;
                        // Importers can reserialize the new atlas meta. The installer never edits any existing meta.
                        bool normalized = p == Atlas + ".meta" && before[p] == null && now != null &&
                            Canon(now).Split('\n').Contains("guid: " + AtlasGuid);
                        Require(normalized || Same(now, after[p]), "외부 변경 감지 · " + p);
                        Put(p, before[p], now);
                    }
                    catch (Exception ex) { errors.Add(p + " · " + ex.Message); }
                }
                try { importAndCheck(Installed, HasAtlas); }
                catch (Exception ex) { errors.Add(ex.Message); }
                string state = errors.Count == 0 ? "작업 전 상태 복원 완료" : "복원 확인 필요 · " + string.Join(" / ", errors);
                throw new InvalidOperationException(failure.Message + "\n" + state + "\n백업 · " + dir, failure);
            }
        }
    }

    internal static class NCStage3GroundTools
    {
        const string Module = "Scene", Tag = "[NC / Stage 3 Ground] ";
        // First 13 entries follow the original RuleTile order, including the reversed 19/18 corner pair.
        // Last 3 entries are platform ends and centre. The two stair pairs stay plain Tiles.
        static readonly int[] Counts = { 8, 16, 8, 12, 4, 12, 4, 12, 4, 4, 4, 4, 4, 8, 16, 8 };
        static readonly int[] Slots = { 0, 1, 2, 4, 5, 6, 8, 9, 10, 16, 17, 19, 18, 11, 12, 13 };
        static readonly long[] SpriteIds = {
            -791374021949903853L, 1935141326L, 1602251131L, -1813998900L,
            -1227044989L, -947128702L, 1881817947L, 1905655950L,
            1752338330L, 977125777L, -1291094598L, 902777382L,
            -453871544L, -1748435162L, 127765647L, -93352565L,
            1360066649L, 1381785654L, 627092779L, -2030658938L
        };

        [InitializeOnLoadMethod]
        static void Listen()
        {
            EditorSceneManager.sceneOpened -= OnOpened;
            EditorSceneManager.sceneOpened += OnOpened;
            EditorApplication.playModeStateChanged -= OnMode;
            EditorApplication.playModeStateChanged += OnMode;
            QueuePreview();
        }

        static bool IsStage3(Scene scene) => scene.isLoaded &&
            (scene.path == "Assets/Scenes/Stage3_1.unity" || scene.path == "Assets/Scenes/Stage3_2.unity" ||
             scene.path == "Assets/Scenes/Stage3_3.unity");

        static void OnOpened(Scene scene, OpenSceneMode mode)
        {
            if (IsStage3(scene)) QueuePreview();
        }

        static void OnMode(PlayModeStateChange mode)
        {
            if (mode == PlayModeStateChange.EnteredEditMode) QueuePreview();
        }

        static void QueuePreview()
        {
            EditorApplication.delayCall -= RefreshPreview;
            EditorApplication.delayCall += RefreshPreview;
        }

        static void RefreshPreview()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer) return;
            if (EditorApplication.isUpdating) { QueuePreview(); return; }
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            try
            {
                int found = 0;
                bool checkedAssets = false;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (!IsStage3(scene)) continue;
                    if (!checkedAssets)
                    {
                        if (AssetDatabase.AssetPathToGUID(Atlas) != AtlasGuid ||
                            AssetDatabase.AssetPathToGUID(Rule) != RuleGuid ||
                            !AssetDatabase.GetDependencies(Rule, false).Contains(Atlas)) return;
                        checkedAssets = true;
                    }
                    found += RefreshScene(scene, true, false, false);
                }
                if (found > 0)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    SceneView.RepaintAll();
                }
            }
            catch (Exception ex) { Debug.LogWarning(Tag + "편집 화면 갱신 실패 · 열린 맵 검사를 실행하세요 · " + ex.Message); }
        }

        [NCCommand("scene.stage3.ground.check", Module, "Stage 3 지면 · 적용 전후 검사", NCTab.Routine,
            NCAction.Check, "원본, 설치 버전, 타일 20개와 RuleTile 13개 규칙의 연결 상태를 확인합니다.", 330)]
        static void Check()
        {
            var data = Inspect();
            Debug.Log(Tag + (data.Installed ? "설치됨 · 기본 20칸 / 변형 128칸 / Random 규칙 13개"
                : "원본 확인 · 설치 가능" + (data.HasAtlas ? " · 보존 중인 변형 시트 재사용" : "")));
        }
        [NCCommand("scene.stage3.ground.install", Module, "Stage 3 지면 설치", NCTab.Maintenance, NCAction.Change,
            "지면 시트, RuleTile, 일반 타일 16종을 백업하고 황금 계단과 변형 128칸을 적용합니다. 씬과 경사 판정은 유지합니다.", 330)]
        static void Install() => Change(true);
        [NCCommand("scene.stage3.ground.restore", Module, "Stage 3 지면 해제 · 원본 복원", NCTab.Maintenance, NCAction.Remove,
            "지면 시트, RuleTile과 일반 타일 16종을 복원합니다. 편집한 PNG는 Tools/NCManualArt에 보관합니다. 외부 참조 시트는 유지합니다.", 331)]
        static void Restore() => Change(false);
        [NCCommand("scene.stage3.ground.test", Module, "Stage 3 지면 · 열린 맵 검사", NCTab.Test, NCAction.Check,
            "설치된 변형의 물리 윤곽을 대조하고 열린 씬의 지면만 갱신해 규칙·일반·경사 셀과 변형 수를 표시합니다.",
            330, CleanScenes = true)]
        static void Test()
        {
            var data = Inspect();
            int count = OpenMaps(data.Installed, true);
            if (count == 0) Debug.LogWarning(Tag + "해당 지면이 없습니다. Stage3_1, Stage3_2 또는 Stage3_3 씬을 열어 검사하세요.");
        }

        // Runtime geometry is obtained from Unity's imported Sprite data, not inferred from opaque pixels.
        static List<string> ShapeKeys(Sprite sprite)
        {
            var keys = new List<string>();
            var points = new List<Vector2>();
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                points.Clear();
                sprite.GetPhysicsShape(i, points);
                var edges = new List<string>();
                for (int j = 0; j < points.Count; j++)
                {
                    Vector2 a = points[j], b = points[(j + 1) % points.Count];
                    string start = Mathf.RoundToInt(a.x * 8192f) + "," + Mathf.RoundToInt(a.y * 8192f);
                    string end = Mathf.RoundToInt(b.x * 8192f) + "," + Mathf.RoundToInt(b.y * 8192f);
                    edges.Add(string.CompareOrdinal(start, end) < 0 ? start + "/" + end : end + "/" + start);
                }
                edges.Sort(StringComparer.Ordinal);
                keys.Add(string.Join("|", edges));
            }
            keys.Sort(StringComparer.Ordinal);
            return keys;
        }

        static void CheckShapes()
        {
            var atlas = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(x => Id(x, AtlasGuid, Atlas));
            int n = 0;
            for (int i = 0; i < Slots.Length; i++)
            {
                var original = AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(Slots[i])).sprite;
                var expected = ShapeKeys(original);
                for (int j = 0; j < Counts[i]; j++)
                {
                    var image = atlas[1830300001L + n++];
                    Require(expected.SequenceEqual(ShapeKeys(image)), "물리 윤곽 불일치 · " + image.name + " / " + original.name);
                }
            }
            Debug.Log(Tag + "Unity 스프라이트 물리 윤곽 비교 완료 · 기본 타일과 변형 " + n + "종 일치");
        }

        static NCStage3GroundData Inspect()
        {
            var data = new NCStage3GroundData();
            Verify(data.Installed, data.HasAtlas, true);
            return data;
        }
        static void Identity(string path, string expected, bool present, bool checkDirty)
        {
            string resolved = AssetDatabase.GUIDToAssetPath(expected);
            if (!present)
            {
                Require(string.IsNullOrEmpty(resolved) || (resolved == path && !File.Exists(path)),
                    "신규 GUID가 이미 사용 중입니다 · " + resolved);
                return;
            }
            Require(resolved == path && AssetDatabase.AssetPathToGUID(path) == expected, "경로 또는 GUID 불일치 · " + path);
            if (!checkDirty) return;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a != null) Require(!EditorUtility.IsDirty(a), "미저장 에셋 · " + path);
            var importer = AssetImporter.GetAtPath(path);
            if (importer != null) Require(!EditorUtility.IsDirty(importer), "미적용 임포트 설정 · " + path);
        }
        static long Id(Sprite sprite, string guid, string where)
        {
            Require(sprite != null, "스프라이트 누락 · " + where);
            bool valid = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string found, out long id);
            Require(valid && found == guid && sprite.pixelsPerUnit == 16f && sprite.rect.width == 16f && sprite.rect.height == 16f
                    && sprite.pivot.x == 8f && sprite.pivot.y == 8f,
                "스프라이트 GUID 또는 규격 오류 · " + where);
            return id;
        }
        static void Verify(bool installed, bool atlas, bool dirty)
        {
            Identity(Sheet, SheetGuid, true, dirty);
            Identity(Rule, RuleGuid, true, dirty);
            Identity(Atlas, AtlasGuid, atlas, dirty);
            foreach (string p in atlas ? new[] { Sheet, Atlas } : new[] { Sheet })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                Require(t != null && t.width == (p == Sheet ? 64 : 256) && t.height == (p == Sheet ? 80 : 128)
                    && t.filterMode == FilterMode.Point && t.mipmapCount == 1, "원본 크기 또는 필터 불일치 · " + p);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().ToArray();
                Require(sprites.Length == (p == Sheet ? 20 : 128), "슬라이스 수 불일치 · " + p);
                foreach (var sprite in sprites)
                {
                    long id = Id(sprite, p == Sheet ? SheetGuid : AtlasGuid, p);
                    int index = p == Sheet ? Array.IndexOf(SpriteIds, id) : checked((int)(id - 1830300001L));
                    Require(index >= 0 && index < sprites.Length, "서브 스프라이트 ID 변경 · " + p);
                    // In the source PNG, #14 is above #15 in column 4, before #11–13 in raster order.
                    int cell = p != Sheet ? index : index == 14 ? 11 : (index >= 11 && index <= 13 ? index + 1 : index);
                    int columns = p == Sheet ? 4 : 16;
                    Require(sprite.rect.x == cell % columns * 16 && sprite.rect.y == t.height - 16 - cell / columns * 16,
                        "슬라이스 위치 불일치 · " + sprite.name);
                }
            }
            string randomScript = AssetDatabase.GUIDToAssetPath(RandomGuid);
            Require(!string.IsNullOrEmpty(randomScript) && File.Exists(randomScript), "기존 2d-extras의 WeightedRandomTile.cs가 필요합니다.");
            for (int i = 0; i < SpriteIds.Length; i++)
            {
                string path = PathFor(i);
                Identity(path, TileGuids[i], true, dirty);
                var t = AssetDatabase.LoadAssetAtPath<TileAsset>(path);
                Require(t != null && Id(t.sprite, SheetGuid, path) == SpriteIds[i], "일반 지면 타일 연결 불일치 · " + path);
                Require(t.colliderType == TileAsset.ColliderType.Sprite, "지면 충돌 타입 불일치 · " + path);
                int index = Array.IndexOf(Slots, i);
                if (!installed || index < 0)
                {
                    Require(t.GetType() == typeof(TileAsset), "기본 타일 타입 불일치 · " + path);
                    continue;
                }
                Require(t.GetType().FullName == "UnityEngine.Tilemaps.WeightedRandomTile", "랜덤 타일 임포트 불일치 · " + path);
                using (var tileData = new SerializedObject(t))
                {
                    var options = tileData.FindProperty("Sprites");
                    Require(options != null && options.arraySize == Counts[index], "변형 개수 불일치 · " + path);
                    long first = 1830300001L + Counts.Take(index).Sum();
                    for (int j = 0; j < options.arraySize; j++)
                    {
                        var entry = options.GetArrayElementAtIndex(j);
                        var image = entry.FindPropertyRelative("Sprite").objectReferenceValue as Sprite;
                        Require(Id(image, AtlasGuid, path) == first + j && entry.FindPropertyRelative("Weight").intValue == 1,
                            "일반 타일 후보 연결 불일치 · " + path);
                    }
                }
            }
            var rule = AssetDatabase.LoadAssetAtPath<TileBase>(Rule);
            Require(rule != null, "RuleTile을 불러오지 못했습니다 · " + Rule);
            using (var so = new SerializedObject(rule))
            {
                var list = so.FindProperty("m_TilingRules");
                Require(list != null && list.arraySize == 13, "규칙 수 불일치 · " + Rule);
                Require(Id(so.FindProperty("m_DefaultSprite").objectReferenceValue as Sprite, SheetGuid, Rule) == SpriteIds[5]
                    && so.FindProperty("m_DefaultGameObject").objectReferenceValue != null, "기본 표시 또는 프리팹 누락 · " + Rule);
                int n = 0;
                for (int i = 0; i < list.arraySize; i++)
                {
                    var r = list.GetArrayElementAtIndex(i);
                    var sprites = r.FindPropertyRelative("m_Sprites");
                    string at = Rule + " · 규칙 " + i;
                    Require(r.FindPropertyRelative("m_Id").intValue == i &&
                        r.FindPropertyRelative("m_Output").enumValueIndex == (installed ? 1 : 0) &&
                        r.FindPropertyRelative("m_ColliderType").enumValueIndex == 1 &&
                        r.FindPropertyRelative("m_RandomTransform").enumValueIndex == 0 &&
                        r.FindPropertyRelative("m_GameObject").objectReferenceValue != null,
                        "출력 또는 판정 불일치 · " + at);
                    int used = installed ? Counts[i] : 1;
                    Require(sprites.arraySize == used, "후보 수 불일치 · " + at);
                    for (int j = 0; j < used; j++)
                    {
                        var sprite = sprites.GetArrayElementAtIndex(j).objectReferenceValue as Sprite;
                        long expected = installed ? 1830300001L + n++ : SpriteIds[Slots[i]];
                        Require(Id(sprite, installed ? AtlasGuid : SheetGuid, at) == expected, "후보 연결 불일치 · " + at);
                    }
                }
            }
            if (installed) CheckShapes();
        }

        static bool OtherReferences()
        {
            // A user may have painted with these sprites, or saved a Tilemap with a cached reference.
            var own = new HashSet<string>(Flat.Select(PathFor)) { Atlas, Rule };
            foreach (var p in AssetDatabase.GetAllAssetPaths())
            {
                if (!p.StartsWith("Assets/", StringComparison.Ordinal) || own.Contains(p) || !File.Exists(p)) continue;
                switch (Path.GetExtension(p).ToLowerInvariant())
                {
                    case ".png": case ".jpg": case ".wav": case ".ogg": case ".mp3":
                    case ".cs": case ".txt": case ".md": case ".bytes": continue;
                }
                if (!AssetDatabase.GetDependencies(p, false).Contains(Atlas)) continue;
                Debug.LogWarning(Tag + "직접 참조가 있어 변형 시트를 보존합니다 · " + p);
                return true;
            }
            return false;
        }

        static void Reimport(bool installed, bool hasAtlas)
        {
            const ImportAssetOptions sync = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
            if (hasAtlas) AssetDatabase.ImportAsset(Atlas, sync);
            AssetDatabase.ImportAsset(Sheet, sync);
            foreach (int i in Flat) AssetDatabase.ImportAsset(PathFor(i), sync);
            AssetDatabase.ImportAsset(Rule, sync);
            if (!hasAtlas) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Verify(installed, hasAtlas, false);
        }

        static void Change(bool install)
        {
            var data = Inspect();
            if (data.Installed == install)
            {
                if (install) QueuePreview();
                Debug.Log(Tag + (install ? "이미 설치됨 · 재검증 완료" : "이미 원본 상태") + " · 변경 없음");
                return;
            }
            var previous = TileGuids.Select((g,i) => ShapeKeys(AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(i)).sprite)).ToArray();
            bool keep = !install && OtherReferences();
            string dir;
            AssetDatabase.DisallowAutoRefresh();
            try { dir = data.Apply(install, keep, (on, atlasPresent) =>
            {
                Reimport(on, atlasPresent);
                for (int i = 0; i < previous.Length; i++)
                    Require(previous[i].SequenceEqual(ShapeKeys(AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(i)).sprite)),
                        "원본 대비 물리 윤곽 변경 · " + PathFor(i));
            }); }
            catch (OperationCanceledException ex) { Debug.Log(Tag + ex.Message); return; }
            finally { AssetDatabase.AllowAutoRefresh(); }
            Debug.Log(Tag + (install ? "설치 및 연결 검증 완료" : "지면 원본 복원 및 검증 완료") + " · 백업 " + dir);
            // Do not roll back verified files because an optional view refresh failed.
            if (install) QueuePreview();
            try { OpenMaps(install, false); }
            catch (Exception ex) { Debug.LogWarning(Tag + "파일 검증 완료. 열린 맵을 다시 검사하세요 · " + ex.Message); }
        }

        static int OpenMaps(bool installed, bool detail)
        {
            int maps = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) maps += RefreshScene(scene, installed, detail, false);
            }
            SceneView.RepaintAll();
            return maps;
        }

        // Refresh only cells from the verified Stage 3 ground set. No SetTile / SetTiles, scene save, or prefab write.
        internal static int RefreshScene(Scene scene, bool installed, bool detail, bool build)
        {
            int found = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
            {
                var used = new TileBase[map.GetUsedTilesCount()];
                if (used.Length == 0) continue;
                bool groundOnly = map.GetUsedTilesNonAlloc(used) == used.Length && !build;
                var manual = new HashSet<TileBase>();
                var slopes = new HashSet<TileBase>();
                TileBase rule = null;
                foreach (var t in used)
                {
                    if (t == null) { groundOnly = false; continue; }
                    string p = AssetDatabase.GetAssetPath(t);
                    if (string.IsNullOrEmpty(p) || !p.StartsWith(Folder, StringComparison.Ordinal)) { groundOnly = false; continue; }
                    string guid = AssetDatabase.AssetPathToGUID(p);
                    if (guid == RuleGuid && p == Rule) { rule = t; continue; }
                    int slot = Array.IndexOf(TileGuids, guid);
                    if (slot < 0 || p != PathFor(slot)) { groundOnly = false; continue; }
                    if (slot == 3 || slot == 7 || slot == 14 || slot == 15) slopes.Add(t);
                    else manual.Add(t);
                }
                if (rule == null && manual.Count == 0 && slopes.Count == 0) continue;
                // Only use a full editor redraw on a map composed entirely of owned ground tiles.
                if (groundOnly)
                {
                    map.RefreshAllTiles();
                    if (!detail) { found++; continue; }
                }
                var changed = new List<Vector3Int>();
                int fixedCount = 0, ruleCount = 0, slopeCount = 0;
                foreach (var pos in map.cellBounds.allPositionsWithin)
                {
                    var t = map.GetTile(pos);
                    if (t == null) continue;
                    if (t == rule) { changed.Add(pos); ruleCount++; }
                    else if (manual.Contains(t)) { changed.Add(pos); fixedCount++; }
                    else if (slopes.Contains(t)) { changed.Add(pos); slopeCount++; }
                }
                if (!groundOnly) foreach (var pos in changed) map.RefreshTile(pos);
                found++;
                if (build || !detail) continue;
                int variantCells = 0, missing = 0, unexpected = 0, fallback = 0;
                var ids = new HashSet<Sprite>();
                foreach (var pos in changed)
                {
                    var sprite = map.GetSprite(pos);
                    if (sprite == null) { missing++; continue; }
                    string path = AssetDatabase.GetAssetPath(sprite);
                    var tile = map.GetTile(pos);
                    bool slope = slopes.Contains(tile);
                    if (installed && tile == rule && path == Sheet &&
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string sg, out long sid) &&
                        sg == SheetGuid && sid == SpriteIds[5]) { fallback++; continue; }
                    if (path == Atlas) { variantCells++; ids.Add(sprite); }
                    if (path != (installed && !slope ? Atlas : Sheet)) unexpected++;
                }
                string report = Tag + scene.name + " / " + map.name + " · 규칙 셀 " + ruleCount + " · 변형 셀 " +
                    variantCells + " (" + ids.Count + "종) · 일반 타일 " + fixedCount + " · 기본 표시 " + fallback + " · 경사 " + slopeCount + " · 누락 " + missing + " · 다른 시트 " + unexpected;
                if (missing > 0 || unexpected > 0)
                    Debug.LogWarning(report + " · 표시를 확인하세요.", map);
                else Debug.Log(report, map);
            }
            return found;
        }
    }

    // A build can read the Tilemap cache of a closed scene. Update the build copy in memory only.
    public sealed class NCStage3GroundBuildRefresh : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !scene.isLoaded || !File.Exists(Atlas)) return;
            if (AssetDatabase.AssetPathToGUID(Atlas) != AtlasGuid || AssetDatabase.AssetPathToGUID(Rule) != RuleGuid) return;
            NCStage3GroundTools.RefreshScene(scene, AssetDatabase.GetDependencies(Rule, false).Contains(Atlas), false, true);
        }
    }
}

