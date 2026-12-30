// Night Castle / Stage 4 Ground 1.0.1 (editor refresh only)  ·  Unity 6000.3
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
using static NightCastle.EditorTools.NCStage4GroundData;

namespace NightCastle.EditorTools
{
    // The write targets are fixed. Archive names are never used as filesystem paths.
    internal sealed class NCStage4GroundData
    {
        internal const string Folder = "Assets/Tilemaps/Stage4_Ground/";
        internal const string Sheet = "Assets/Resources/Images/Environment/Tile/tile_stage4_ground.png";
        internal const string Atlas = Folder + "NCStage4GroundVariants.png";
        internal const string Script = Folder + "NCStage4GroundTile.cs";
        internal const string ScriptGuid = "bf0dd6d3e6df57c082c027403e04cb02";
        internal const string SheetGuid = "4be4710febb42454797e09eb8aed8967";
        internal const string AtlasGuid = "3e28d70744d5549facc8e27bc6e75298";
        internal const string Pack = "Assets/Editor/NightCastleTools/Modules/NCStage4GroundPack.bytes";
        const string PackHash = "a2d98f1679173d63ea888a1f2bcffdf8e66c73feedb1e29f8e7f095180987059";
        const string SheetMetaHash = "c07e2095cd8829ff30fc76da2faa0b07aa231038e825ef2f99f0e058c87d3abc";
        const string RuntimeHash = "8f8e7ce5e7f138d6719cb963e62b70f6703bc4f4ff620ecf33d896b0d673efb3";
        const string BackupRoot = "Library/NightCastle/Stage4Ground/1.0.0/";
        internal static readonly string[] TileGuids = {
            "ea1fd7f519cc7ad4c904123a157b803e",
            "8c264c58e4977b64caf69583cc30039e",
            "eee25940093187543b262b03692a821a",
            "3a289885944c1c34abe3f982edd5b42a",
            "11d5715bf33a9a340859771116748702",
            "03d91e857c7021e45ae93184495e40b6",
            "73a66f6be4916b04fa8acb74bbc74dec",
            "60874d6503d6f764a938402e73131208",
            "5410b4af90799ab419d24159fd22265a",
            "5f4c6db5c32352148a2f50b891b1a386",
            "6fff9814429c60d4f92cc444fa95c143",
            "2a4c157d4c1954e4bab0e1267f056b21",
            "a9718d76f329baa49a35a1a834ce3ad4"
        };
        internal static readonly int[] Flat = { 2, 3, 6, 8, 10, 11, 12 };
        internal static readonly int[] Starts = { 0, 0, 64, 80, 72, 96, 112 };
        internal static readonly int[] Counts = { 64, 64, 8, 16, 8, 16, 16 };
        internal static readonly long[] SpriteIds = { 1467802900343046664, 1155742445, 1491314742, 203171671, -1682740672, 673989514, -789026466, 1444582866, 1613505011, -800037234, -1774960640, -849661781, 171626210, 1569754922, -1270170429, 644145776, 1270313010, 737474191, 209055474, 1404593562, 556631828, 1319776279, -1768694212, -272718944, -912355071, 445738311 };
        internal static string PathFor(int i) => Folder + "tile_stage4_ground_" + i + ".asset";
        static readonly string[] Paths = new[] { Sheet }.Concat(Flat.Select(PathFor))
            .Concat(new[] { Atlas, Atlas + ".meta" }).ToArray();
        static readonly string[] Entries = new[] { "original.png", "base.png", "atlas.png", "atlas.png.meta" }
            .Concat(Flat.SelectMany(i => new[] { "tile_" + i + ".asset", "manual_" + i + ".asset" })).ToArray();
        static readonly UTF8Encoding Text = new UTF8Encoding(false, true);
        readonly Dictionary<string, byte[]> payload = new Dictionary<string, byte[]>();
        readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
        internal readonly bool Installed, HasAtlas;
        const string TagArt = "[NC Tools] 수동 편집 유지 · ";

        internal static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("[Stage 4 Ground] " + error);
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
        static void CheckMetas()
        {
            Require(Hash(Text.GetBytes(Canon(Read(Sheet + ".meta")))) == SheetMetaHash,
                "시트 메타데이터 변경 · " + Sheet + ".meta");
            Require(Hash(Text.GetBytes(Canon(Read(Script)))) == RuntimeHash, "타일 클래스 변경 · " + Script);
        }
        internal NCStage4GroundData()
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
                [Atlas] = targetAtlas ? (before[Atlas] ?? payload["atlas.png"]) : null,
                [Atlas + ".meta"] = targetAtlas ? (before[Atlas + ".meta"] ?? payload["atlas.png.meta"]) : null
            };
            foreach (int i in Flat)
            {
                string p = PathFor(i);
                after[p] = LocalText(payload[(install ? "manual_" : "tile_") + i + ".asset"], before[p]);
            }
            var art = new Dictionary<string, byte[]> { [Sheet] = payload["base.png"], [Atlas] = payload["atlas.png"] };
            if (install) NCManualPng.Offer("Stage4Ground", after, art);
            else NCManualPng.Archive("Stage4Ground", before, art);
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
                var saved = new NCStage4GroundData();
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

    internal static class NCStage4GroundTools
    {
        const string Module = "Scene", Tag = "[NC / Stage 4 Ground] ";
        // Refresh existing references only, after scene loading and editor imports have settled.
        // No dependency on the optional runtime assembly and no installation on reload.
        [InitializeOnLoadMethod]
        static void Listen()
        {
            EditorSceneManager.sceneOpened -= OnOpened;
            EditorSceneManager.sceneOpened += OnOpened;
            EditorApplication.playModeStateChanged -= OnMode;
            EditorApplication.playModeStateChanged += OnMode;
            QueuePreview();
        }

        static bool IsStage4(Scene scene) => scene.isLoaded &&
            (scene.path == "Assets/Scenes/Stage4_1.unity" || scene.path == "Assets/Scenes/Stage4_2.unity");

        static void OnOpened(Scene scene, OpenSceneMode mode)
        {
            if (IsStage4(scene)) QueuePreview();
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
                    if (!IsStage4(scene)) continue;
                    if (!checkedAssets)
                    {
                        if (AssetDatabase.AssetPathToGUID(Atlas) != AtlasGuid ||
                            AssetDatabase.AssetPathToGUID(PathFor(11)) != TileGuids[11] ||
                            !AssetDatabase.GetDependencies(PathFor(11), false).Contains(Atlas)) return;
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

        [NCCommand("scene.stage4.ground.check", Module, "Stage 4 지면 · 적용 전후 검사", NCTab.Routine,
            NCAction.Check, "지면 원본, 13개 타일과 변형 128칸의 연결 및 판정 윤곽을 확인합니다.", 340)]
        static void Check()
        {
            var data = Inspect();
            Debug.Log(Tag + (data.Installed ? "설치됨 · 기본 13종 / 변형 128칸 / 좌표 기반 타일 7종"
                : "원본 확인 · 설치 가능" + (data.HasAtlas ? " · 보존 중인 변형 시트 재사용" : "")));
        }
        [NCCommand("scene.stage4.ground.install", Module, "Stage 4 지면 설치", NCTab.Maintenance, NCAction.Change,
            "지면 시트와 타일 7개를 백업하고 황동 띠 시안을 적용합니다. 씬과 팔레트를 저장하지 않습니다.", 340)]
        static void Install() => Change(true);
        [NCCommand("scene.stage4.ground.restore", Module, "Stage 4 지면 해제 · 원본 복원", NCTab.Maintenance, NCAction.Remove,
            "지면 시트와 타일 7개를 복원합니다. 편집한 PNG는 Tools/NCManualArt에 보관합니다. 외부 참조 시트는 유지합니다.", 341)]
        static void Restore() => Change(false);
        [NCCommand("scene.stage4.ground.test", Module, "Stage 4 지면 · 열린 맵 검사", NCTab.Test, NCAction.Check,
            "열린 씬의 Stage 4 지면을 다시 그립니다. 기둥의 기본 그림 잔존, 윗단과 몸통의 구분 및 물리 윤곽을 검사합니다.",
            340, CleanScenes = true)]
        static void Test()
        {
            var data = Inspect();
            int count = OpenMaps(data.Installed, true);
            if (count == 0) Debug.LogWarning(Tag + "해당 지면이 없습니다. Stage4_1 또는 Stage4_2를 열어 검사하세요.");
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
            for (int i = 0; i < Flat.Length; i++)
            {
                var original = AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(Flat[i])).sprite;
                var expected = ShapeKeys(original);
                for (int j = 0; j < Counts[i]; j++)
                {
                    var image = atlas[1840400001L + Starts[i] + j];
                    Require(expected.SequenceEqual(ShapeKeys(image)), "물리 윤곽 불일치 · " + image.name + " / " + original.name);
                }
            }
            Debug.Log(Tag + "Unity 스프라이트 물리 윤곽 비교 완료 · 기본 타일과 변형 " + atlas.Count + "칸 일치");
        }

        static NCStage4GroundData Inspect()
        {
            var data = new NCStage4GroundData();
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
            Require(valid && found == guid && sprite.pixelsPerUnit == 16f && (sprite.rect.width == 16f || (guid == SheetGuid && id == SpriteIds[15] && sprite.rect.width == 32f)) && sprite.rect.height == 16f,
                "스프라이트 GUID 또는 규격 오류 · " + where);
            return id;
        }
        static readonly int[] cells = {0,1,3,4,6,7,9,12,13,14,15,18,19,10,16,22,20,21,24,25,26,27,33,30,31,32};
        static void Verify(bool installed, bool atlas, bool dirty)
        {
            Identity(Sheet, SheetGuid, true, dirty);
            Identity(Script, ScriptGuid, true, false);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(Script);
            Require(script != null && script.GetClass()?.FullName == "NightCastle.Ground.NCStage4GroundTile", "타일 클래스 누락 · " + Script);
            Identity(Atlas, AtlasGuid, atlas, dirty);
            foreach (string p in atlas ? new[] { Sheet, Atlas } : new[] { Sheet })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                Require(t != null && t.width == (p == Sheet ? 96 : 256) && t.height == (p == Sheet ? 96 : 128)
                    && t.filterMode == FilterMode.Point && t.mipmapCount == 1, "원본 크기 또는 필터 불일치 · " + p);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().ToArray();
                Require(sprites.Length == (p == Sheet ? 26 : 128), "슬라이스 수 불일치 · " + p);
                foreach (var sprite in sprites)
                {
                    long id = Id(sprite, p == Sheet ? SheetGuid : AtlasGuid, p);
                    int index = p == Sheet ? Array.IndexOf(SpriteIds, id) : checked((int)(id - 1840400001L));
                    Require(index >= 0 && index < sprites.Length, "서브 스프라이트 ID 변경 · " + p);
                    int cell = p == Sheet ? cells[index] : index;
                    int cols = p == Sheet ? 6 : 16;
                    Require(sprite.rect.x == cell % cols * 16 && sprite.rect.y == t.height - 16 - cell / cols * 16 &&
                        sprite.rect.width == (p == Sheet && index == 15 ? 32 : 16), "슬라이스 위치 불일치 · " + sprite.name);
                }
            }
            for (int i = 0; i < TileGuids.Length; i++)
            {
                string path = PathFor(i);
                Identity(path, TileGuids[i], true, dirty);
                var t = AssetDatabase.LoadAssetAtPath<TileAsset>(path);
                Require(t != null && Id(t.sprite, SheetGuid, path) == SpriteIds[i], "지면 타일 연결 불일치 · " + path);
                int k = Array.IndexOf(Flat, i);
                if (!installed || k < 0)
                {
                    Require(t.GetType() == typeof(TileAsset), "기본 타일 타입 불일치 · " + path);
                    continue;
                }
                Require(t.GetType() == script.GetClass(), "타일 클래스 불일치 · " + path);
                using (var so = new SerializedObject(t))
                {
                    var arr = so.FindProperty("variants");
                    Require(arr != null && arr.arraySize == Counts[k] && so.FindProperty("slot").intValue == i,
                        "변형 슬롯 불일치 · " + path);
                    for (int j = 0; j < Counts[k]; j++)
                        Require(Id(arr.GetArrayElementAtIndex(j).objectReferenceValue as Sprite, AtlasGuid, path)
                            == 1840400001L + Starts[k] + j, "변형 연결 불일치 · " + path);
                }
            }
            if (installed) CheckShapes();
        }

        static bool OtherReferences()
        {
            // A user may have painted with these sprites, or saved a Tilemap with a cached reference.
            var own = new HashSet<string>(Flat.Select(PathFor)) { Atlas };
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
            if (maps > 0) EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
            return maps;
        }

        // Refresh only cells from the verified Stage 4 ground set. No SetTile / SetTiles, scene save, or prefab write.
        internal static int RefreshScene(Scene scene, bool installed, bool detail, bool build)
        {
            int found = 0;
            // In the 1.0.0 atlas, each half has 15 shaft choices and one exposed cap.
            var pillarRows = new Dictionary<Sprite, int>();
            if (detail && installed)
            {
                foreach (var image in AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>())
                {
                    long row = Id(image, AtlasGuid, Atlas) - 1840400001L - 96;
                    if (row >= 0 && row < 32) pillarRows[image] = (int)row;
                }
            }
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
            {
                var used = new TileBase[map.GetUsedTilesCount()];
                if (used.Length == 0) continue;
                int n = map.GetUsedTilesNonAlloc(used);
                bool groundOnly = !build && n == used.Length;
                var pillars = new Dictionary<TileBase, int>();
                var manual = new HashSet<TileBase>();
                var slopes = new HashSet<TileBase>();
                foreach (var t in used)
                {
                    if (t == null) { groundOnly = false; continue; }
                    string p = AssetDatabase.GetAssetPath(t);
                    int slot = !string.IsNullOrEmpty(p) && p.StartsWith(Folder, StringComparison.Ordinal)
                        ? Array.IndexOf(TileGuids, AssetDatabase.AssetPathToGUID(p)) : -1;
                    if (slot < 0 || p != PathFor(slot)) { groundOnly = false; continue; }
                    if (slot == 11 || slot == 12) pillars[t] = slot;
                    if (slot == 0 || slot == 1 || slot == 4 || slot == 5) slopes.Add(t);
                    if (Flat.Contains(slot)) manual.Add(t);
                }
                if (manual.Count == 0 && (!detail || slopes.Count == 0)) continue;
                // A full refresh also rebuilds the renderer data restored from the saved scene.
                // Mixed maps and build copies keep the original per-cell update path.
                if (groundOnly)
                {
                    map.RefreshAllTiles();
                    if (!detail) { found++; continue; }
                }
                var changed = new List<Vector3Int>();
                int slopeCount = 0;
                foreach (var pos in map.cellBounds.allPositionsWithin)
                {
                    var t = map.GetTile(pos);
                    if (t == null) continue;
                    if (manual.Contains(t)) changed.Add(pos);
                    else if (detail && slopes.Contains(t)) slopeCount++;
                }
                if (!groundOnly) foreach (var pos in changed) map.RefreshTile(pos);
                found++;
                if (!detail && !build) continue;
                int variantCells = 0, missing = 0, unexpected = 0;
                int pillarCount = 0, fallback = 0, wrongPillar = 0;
                var rows = new HashSet<int>();
                var ids = new HashSet<Sprite>();
                foreach (var pos in changed)
                {
                    var sprite = map.GetSprite(pos);
                    if (detail && installed && pillars.TryGetValue(map.GetTile(pos), out int half))
                    {
                        pillarCount++;
                        if (sprite == null || !pillarRows.TryGetValue(sprite, out int row))
                        {
                            if (sprite != null && AssetDatabase.GetAssetPath(sprite) == Sheet) fallback++;
                            else wrongPillar++;
                        }
                        else
                        {
                            rows.Add(row % 16);
                            bool exposed = map.GetTile(pos + Vector3Int.up) == null;
                            if (row / 16 != half - 11 || (row % 16 == 15) != exposed) wrongPillar++;
                        }
                    }
                    if (sprite == null) { missing++; continue; }
                    string path = AssetDatabase.GetAssetPath(sprite);
                    if (path == Atlas) { variantCells++; ids.Add(sprite); }
                    else if (path != Sheet) unexpected++;
                }
                string report = Tag + scene.name + " / " + map.name + " · 검사 대상 " + changed.Count + " · 변형 셀 " +
                    variantCells + " (" + ids.Count + "종)" + " · 경사 " + slopeCount + " · 누락 " + missing + " · 다른 시트 " + unexpected;
                if (pillarCount > 0) report += " · 기둥 " + pillarCount + "칸 (" + rows.Count +
                    "종) · 기본 그림 잔존 " + fallback + " · 기둥 불일치 " + wrongPillar;
                bool mismatched = wrongPillar > 0 || fallback > 0 || missing > 0 || unexpected > 0 || (installed ? variantCells != changed.Count : variantCells > 0);
                if (build && !mismatched) continue;
                if (mismatched)
                    Debug.LogWarning(report + " · 표시를 확인하세요.", map);
                else Debug.Log(report, map);
            }
            return found;
        }
    }

    // A build can read the Tilemap cache of a closed scene. Update the build copy in memory only.
    public sealed class NCStage4GroundBuildRefresh : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !scene.isLoaded || !File.Exists(Atlas)) return;
            if (AssetDatabase.AssetPathToGUID(PathFor(2)) != TileGuids[2]) return;
            if (AssetDatabase.GetDependencies(PathFor(2), false).Contains(Atlas))
                NCStage4GroundTools.RefreshScene(scene, true, false, true);
        }
    }
}
