// Night Castle / Stage 5 Ground 1.0.1 B+C  ·  Unity 6000.3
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
using static NightCastle.EditorTools.NCStage5GroundData;

namespace NightCastle.EditorTools
{
    // The write targets are fixed. Archive names are never used as filesystem paths.
    internal sealed class NCStage5GroundData
    {
        internal const string Folder = "Assets/Tilemaps/Stage5_Ground/";
        internal const string Sheet = "Assets/Resources/Images/Environment/Tile/tile_stage5_ground.png";
        internal const string Atlas = Folder + "NCStage5GroundVariants.png";
        internal const string Script = Folder + "NCStage5GroundTile.cs";
        internal const string ScriptGuid = "8a8480918ff8552787f253af90872727";
        internal const string SheetGuid = "12e00117f56e06d439942be0226e44f4";
        internal const string AtlasGuid = "5456780f99225050b76d12e9092d1cbb";
        internal const string Pack = "Assets/Editor/NightCastleTools/Modules/NCStage5GroundPack.bytes";
        const string PackHash = "83f65832eb7355b95254c4e23ff8686fe759682a3f6554a4c11c549fed18b3de";
        const string SheetMetaHash = "89b99edc262f2cee4c50fa02e89f4254876a99e184dc85158877f56c4c131fed";
        const string RuntimeHash = "2ba7080a277b55b04debd9fc6d902497889fa31257d26ebb0c487fec0648fe56";
        const string BackupRoot = "Library/NightCastle/Stage5Ground/1.0.1/";
        internal const string RuleScript = Folder + "NCStage5GroundRuleTile.cs";
        internal const string RuleScriptGuid = "35044f57c95d5ad5a2574cc4c384c4a2";
        internal const string Rule = Folder + "Stage5_Ground_RuleTile.asset";
        internal const string RuleGuid = "75d8d30dcab635b4dbb812fe92aaa9c9";
        internal static readonly string[] TileGuids = {
            "f7f1c6b1a3529ca44af9d20227c6a766",
            "91f740f214d1cab4cb3d20b4a648c632",
            "0de538acd9da14e44a8a2caba57a814e",
            "f33f6f1fcd6a37f4894ef9af12744684",
            "2a8467a9fa1988f47843726efe9e8124",
            "4825207c8748ac54ab44092602783af6",
            "c643eea1691d49b4282f14a2759e3377",
            "4d0ee2081264d6d46879a42ec2de840c",
            "619e399174759654ea72424e72f827e1",
            "5dcf25cbac81dc5459a345133937cab4",
            "268cce2a28dbbf843983b75f81491982",
            "8d8db948864b8d542a410809eea4f512",
            "4323a6d4422b92346ac1e65c04b9ba0d",
            "aba5b697eb363704893f3971c57b48e7",
            "6ac3f298b9911fa479045f2d50c30557"
        };
        internal static readonly int[] Slots = Enumerable.Range(0,15).ToArray();
        internal static readonly int[] Targets = Enumerable.Range(0,16).ToArray();
        internal static readonly int[] Starts = { 0, 6, 30, 36, 40, 52, 60, 72, 76, 82, 106, 112, 116, 120, 124 };
        internal static readonly int[] Counts = { 6, 24, 6, 4, 12, 8, 12, 4, 6, 24, 6, 4, 4, 4, 4 };
        internal static readonly long[] SpriteIds = { -1838133570238101274, 1779308013, 1398348467, -1741590289, -1407990210, 920620189, -2107449752, 1997269074, 1394408882, -821205978, 1710152283, -1813312137, 330969852, -298065986, 1993139578 };
        internal static string PathFor(int i) => i == 15 ? Rule : Folder + "tile_stage5_ground_" + i + ".asset";
        static readonly string[] Paths = Targets.Reverse().Select(PathFor).Concat(new[] { Atlas, Atlas + ".meta" }).ToArray();
        static readonly string[] Entries = new[] { "atlas.png", "atlas.png.meta" }
            .Concat(Targets.SelectMany(i => new[] { "tile_" + i + ".asset", "manual_" + i + ".asset" })).ToArray();
        static readonly UTF8Encoding Text = new UTF8Encoding(false, true);
        readonly Dictionary<string, byte[]> payload = new Dictionary<string, byte[]>();
        readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
        internal readonly bool Installed, HasAtlas, LegacyAtlas, CustomAtlas;
        const string LegacyHash = "adf8686a8bceb223e519008bc49b3316014c66b995689bf7dd541a1ff3d3b51c";
        const string TagArt = "[NC Tools] 수동 편집 유지 · ";

        internal static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("[Stage 5 Ground] " + error);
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
            Require(Hash(Text.GetBytes(Canon(Read(RuleScript)))) == "d67aca390492470d0d342dc576c7fc8883ae8815dbb9f413057946d085f0c3a7", "RuleTile 클래스 변경 · " + RuleScript);
            Require(Hash(Read(Sheet)) == "964bd2f85777c9d2d82fbe61e03e8aa674ecdc7c6a094e31f613e6aa79ab6053", "지면 원본 버전 불일치 · " + Sheet);
            Require(Hash(Text.GetBytes(Canon(Read(Sheet + ".meta")))) == SheetMetaHash,
                "시트 메타데이터 변경 · " + Sheet + ".meta");
            Require(Hash(Text.GetBytes(Canon(Read(Script)))) == RuntimeHash, "타일 클래스 변경 · " + Script);
        }
        internal NCStage5GroundData()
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
            Installed = Canon(before[PathFor(0)]) == Canon(payload["manual_0.asset"]);
            foreach (int i in Targets)
            {
                var p = PathFor(i);
                Require(Canon(before[p]) == Canon(payload[(Installed ? "manual_" : "tile_") + i + ".asset"]),
                    "타일이 수정되었거나 버전이 다릅니다 · " + p);
            }
            HasAtlas = before[Atlas] != null || before[Atlas + ".meta"] != null;
            Require(!Installed || HasAtlas, "설치한 변형 시트를 찾을 수 없습니다 · " + Atlas);
            if (HasAtlas)
            {
                Require(before[Atlas] != null, "시트 없이 메타데이터만 있습니다 · " + Atlas);
                LegacyAtlas = Hash(before[Atlas]) == LegacyHash;
                CustomAtlas = !LegacyAtlas && !Same(before[Atlas], payload["atlas.png"]);
                if (CustomAtlas)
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
            bool upgrade = install && LegacyAtlas;
            if (Installed == install && !upgrade) return null;
            bool targetAtlas = install || keepAtlas;
            var after = new Dictionary<string, byte[]>
            {
                [Atlas] = upgrade ? payload["atlas.png"] : (targetAtlas ? (before[Atlas] ?? payload["atlas.png"]) : null),
                [Atlas + ".meta"] = targetAtlas ? (before[Atlas + ".meta"] ?? payload["atlas.png.meta"]) : null
            };
            foreach (int i in Targets)
            {
                string p = PathFor(i);
                after[p] = install && Installed ? before[p] : LocalText(payload[(install ? "manual_" : "tile_") + i + ".asset"], before[p]);
            }
            var art = new Dictionary<string, byte[]> { [Atlas] = payload["atlas.png"] };
            if (install && !HasAtlas) NCManualPng.Offer("Stage5Ground", after, art);
            if (!install && CustomAtlas) NCManualPng.Archive("Stage5Ground", before, art);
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
                var saved = new NCStage5GroundData();
                Require(saved.Installed == install && saved.HasAtlas == targetAtlas, "파일 상태 검증 실패");
                if (upgrade) Require(Same(saved.before[Atlas], payload["atlas.png"]), "모서리 시트 검증 실패 · " + Atlas);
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

    internal static class NCStage5GroundTools
    {
        const string Module = "Scene", Tag = "[NC / Stage 5 Ground] ";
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

        static bool IsStage5(Scene scene) => scene.isLoaded &&
            scene.path == "Assets/Scenes/Stage5_1.unity";

        static void OnOpened(Scene scene, OpenSceneMode mode)
        {
            if (IsStage5(scene)) QueuePreview();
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
                    if (!IsStage5(scene)) continue;
                    if (!checkedAssets)
                    {
                        if (AssetDatabase.AssetPathToGUID(PathFor(11)) != TileGuids[11]) return;
                        checkedAssets = true;
                    }
                    found += RefreshScene(scene, AssetDatabase.GetDependencies(PathFor(11), false).Contains(Atlas), false, false);
                }
                if (found > 0)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    SceneView.RepaintAll();
                }
            }
            catch (Exception ex) { Debug.LogWarning(Tag + "편집 화면 갱신 실패 · 열린 맵 검사를 실행하세요 · " + ex.Message); }
        }

        [NCCommand("scene.stage5.ground.check", Module, "Stage 5 지면 · 적용 전후 검사", NCTab.Routine,
            NCAction.Check, "지면 원본, 일반 타일 15개, RuleTile과 변형 128칸의 연결 및 판정 윤곽을 확인합니다.", 350)]
        static void Check()
        {
            var data = Inspect();
            if (data.LegacyAtlas)
            {
                Debug.Log(Tag + "B+C 1.0.0 확인 · Stage 5 지면 설치를 실행하면 모서리 40칸이 갱신됩니다.");
                return;
            }
            if (data.CustomAtlas)
            {
                Debug.LogWarning(Tag + "수동 편집본 보존 · 모서리 자동 교체 제외 · " + Atlas);
                return;
            }
            Debug.Log(Tag + (data.Installed ? "B+C 1.0.1 설치됨 · 일반 타일 15종 / RuleTile 1개 / 변형 128칸"
                : "원본 확인 · 설치 가능" + (data.HasAtlas ? " · 보존 중인 변형 시트 재사용" : "")));
        }
        [NCCommand("scene.stage5.ground.install", Module, "Stage 5 지면 설치", NCTab.Maintenance, NCAction.Change,
            "B+C 1.0.1을 설치합니다. 1.0.0 사용 중이면 백업 후 모서리 40칸만 갱신합니다.", 350)]
        static void Install() => Change(true);
        [NCCommand("scene.stage5.ground.restore", Module, "Stage 5 지면 해제 · 원본 복원", NCTab.Maintenance, NCAction.Remove,
            "타일 15개와 RuleTile을 복원합니다. 편집한 PNG는 Tools/NCManualArt에 보관합니다. 외부 참조 시트는 유지합니다.", 351)]
        static void Restore() => Change(false);
        [NCCommand("scene.stage5.ground.test", Module, "Stage 5 지면 · 열린 맵 검사", NCTab.Test, NCAction.Check,
            "열린 씬의 Stage 5 지면을 다시 그립니다. 스프라이트 연결과 물리 윤곽을 검사합니다.",
            350, CleanScenes = true)]
        static void Test()
        {
            var data = Inspect();
            int count = OpenMaps(data.Installed, true);
            if (count == 0) Debug.LogWarning(Tag + "해당 지면이 없습니다. Stage5_1을 열어 검사하세요.");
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
            for (int i = 0; i < Slots.Length; i++)
            {
                var original = AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(Slots[i])).sprite;
                var expected = ShapeKeys(original);
                for (int j = 0; j < Counts[i]; j++)
                {
                    var image = atlas[1850500001L + Starts[i] + j];
                    Require(expected.SequenceEqual(ShapeKeys(image)), "물리 윤곽 불일치 · " + image.name + " / " + original.name);
                }
            }
            Debug.Log(Tag + "Unity 스프라이트 물리 윤곽 비교 완료 · 기본 타일과 변형 " + atlas.Count + "칸 일치");
        }

        static NCStage5GroundData Inspect()
        {
            var data = new NCStage5GroundData();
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
            Require(valid && found == guid && sprite.pixelsPerUnit == 16f && sprite.rect.width == (guid == SheetGuid ? 16f : 32f) && sprite.rect.height == sprite.rect.width && sprite.pivot == sprite.rect.size * 0.5f,
                "스프라이트 GUID 또는 규격 오류 · " + where);
            return id;
        }
        static readonly int[] cells = {0,1,2,3,4,5,6,7,8,9,10,12,13,14,15};
        static void Verify(bool installed, bool atlas, bool dirty)
        {
            Identity(Sheet, SheetGuid, true, dirty);
            Identity(Script, ScriptGuid, true, false);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(Script);
            Require(script != null && script.GetClass()?.FullName == "NightCastle.Ground.NCStage5GroundTile", "타일 클래스 누락 · " + Script);
            Identity(Atlas, AtlasGuid, atlas, dirty);
            foreach (string p in atlas ? new[] { Sheet, Atlas } : new[] { Sheet })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                Require(t != null && t.width == (p == Sheet ? 64 : 512) && t.height == (p == Sheet ? 64 : 256)
                    && t.filterMode == FilterMode.Point && t.mipmapCount == 1, "원본 크기 또는 필터 불일치 · " + p);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().ToArray();
                Require(sprites.Length == (p == Sheet ? 15 : 128), "슬라이스 수 불일치 · " + p);
                foreach (var sprite in sprites)
                {
                    long id = Id(sprite, p == Sheet ? SheetGuid : AtlasGuid, p);
                    int index = p == Sheet ? Array.IndexOf(SpriteIds, id) : checked((int)(id - 1850500001L));
                    Require(index >= 0 && index < sprites.Length, "서브 스프라이트 ID 변경 · " + p);
                    int cell = p == Sheet ? cells[index] : index;
                    int cols = p == Sheet ? 4 : 16;
                    int step = p == Sheet ? 16 : 32;
                    Require(sprite.rect.x == cell % cols * step && sprite.rect.y == t.height - step - cell / cols * step,
                        "슬라이스 위치 불일치 · " + sprite.name);
                }
            }
            Identity(Rule, RuleGuid, true, dirty);
            Identity(RuleScript, RuleScriptGuid, true, false);
            var ruleCode = AssetDatabase.LoadAssetAtPath<MonoScript>(RuleScript);
            Require(ruleCode != null && ruleCode.GetClass()?.FullName == "NightCastle.Ground.NCStage5GroundRuleTile",
                "RuleTile 클래스 누락 · " + RuleScript);
            var rule = AssetDatabase.LoadAssetAtPath<TileBase>(Rule);
            Require(rule != null, "RuleTile 누락 · " + Rule);
            using (var so = new SerializedObject(rule))
            {
                if (installed)
                {
                    var sources = so.FindProperty("sourceTiles");
                    Require(rule.GetType() == ruleCode.GetClass() && sources != null && sources.arraySize == 15,
                        "RuleTile 변형 연결 누락 · " + Rule);
                    for (int j = 0; j < 15; j++)
                        Require(AssetDatabase.GetAssetPath(sources.GetArrayElementAtIndex(j).objectReferenceValue) == PathFor(j),
                            "RuleTile 원본 경로 불일치 · " + PathFor(j));
                }
                else Require(rule.GetType().FullName == "UnityEngine.RuleTile", "원본 RuleTile 타입 불일치 · " + Rule);
                var root = so.FindProperty("m_DefaultSprite");
                var list = so.FindProperty("m_TilingRules");
                Require(root != null && list != null && list.arraySize == 13, "RuleTile 구조 변경 · " + Rule);
                int[] order = {0,0,1,2,4,5,6,8,9,10,11,12,14,13};
                for (int j = 0; j < order.Length; ++j)
                {
                    int slot = order[j];
                    var prop = j == 0 ? root : list.GetArrayElementAtIndex(j-1).FindPropertyRelative("m_Sprites").GetArrayElementAtIndex(0);
                    long actual = Id(prop.objectReferenceValue as Sprite, SheetGuid, Rule);
                    Require(actual == SpriteIds[slot], "RuleTile 연결 불일치 · " + Rule);
                }
            }
            for (int i = 0; i < TileGuids.Length; i++)
            {
                string path = PathFor(i);
                Identity(path, TileGuids[i], true, dirty);
                var t = AssetDatabase.LoadAssetAtPath<TileAsset>(path);
                Require(t != null && Id(t.sprite, SheetGuid, path) == SpriteIds[i], "지면 타일 연결 불일치 · " + path);
                int k = Array.IndexOf(Slots, i);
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
                            == 1850500001L + Starts[k] + j, "변형 연결 불일치 · " + path);
                }
            }
            if (installed) CheckShapes();
        }

        static bool OtherReferences()
        {
            // A user may have painted with these sprites, or saved a Tilemap with a cached reference.
            var own = new HashSet<string>(Targets.Select(PathFor)) { Atlas };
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

            foreach (int i in Targets) AssetDatabase.ImportAsset(PathFor(i), sync);
            if (!hasAtlas) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Verify(installed, hasAtlas, false);
        }

        static void Change(bool install)
        {
            var data = Inspect();
            bool upgrade = install && data.Installed && data.LegacyAtlas;
            if (install && data.CustomAtlas)
            {
                Debug.LogWarning(Tag + "편집된 시트를 덮어쓰지 않았습니다 · " + Atlas);
                return;
            }
            if (data.Installed == install && !upgrade)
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
                if (upgrade)
                {
                    AssetDatabase.ImportAsset(Atlas, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    Verify(on, atlasPresent, false);
                }
                else Reimport(on, atlasPresent);
                for (int i = 0; i < previous.Length; i++)
                    Require(previous[i].SequenceEqual(ShapeKeys(AssetDatabase.LoadAssetAtPath<TileAsset>(PathFor(i)).sprite)),
                        "원본 대비 물리 윤곽 변경 · " + PathFor(i));
            }); }
            catch (OperationCanceledException ex) { Debug.Log(Tag + ex.Message); return; }
            finally { AssetDatabase.AllowAutoRefresh(); }
            Debug.Log(Tag + (upgrade ? "B+C 1.0.1 모서리 40칸 갱신 완료" : (install ? "설치 및 연결 검증 완료" : "지면 원본 복원 및 검증 완료")) + " · 백업 " + dir);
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

        // Refresh only cells from the verified Stage 5 ground set. No SetTile / SetTiles, scene save, or prefab write.
        internal static int RefreshScene(Scene scene, bool installed, bool detail, bool build)
        {
            int found = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
            {
                var used = new TileBase[map.GetUsedTilesCount()];
                if (used.Length == 0) continue;
                int n = map.GetUsedTilesNonAlloc(used);
                bool groundOnly = !build && n == used.Length;

                var manual = new HashSet<TileBase>();
                var slopes = new HashSet<TileBase>();
                foreach (var t in used)
                {
                    if (t == null) { groundOnly = false; continue; }
                    string p = AssetDatabase.GetAssetPath(t);
                    if (p == Rule) { manual.Add(t); continue; }
                    int slot = !string.IsNullOrEmpty(p) && p.StartsWith(Folder, StringComparison.Ordinal)
                        ? Array.IndexOf(TileGuids, AssetDatabase.AssetPathToGUID(p)) : -1;
                    if (slot < 0 || p != PathFor(slot)) { groundOnly = false; continue; }
                    if (slot == 3 || slot == 7) slopes.Add(t);
                    if (Slots.Contains(slot)) manual.Add(t);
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
                    if (detail && slopes.Contains(t)) slopeCount++;
                }
                if (!groundOnly) foreach (var pos in changed) map.RefreshTile(pos);
                found++;
                if (!detail && !build) continue;
                int variantCells = 0, missing = 0, unexpected = 0;
                var ids = new HashSet<Sprite>();
                foreach (var pos in changed)
                {
                    var sprite = map.GetSprite(pos);
                    if (sprite == null) { missing++; continue; }
                    string path = AssetDatabase.GetAssetPath(sprite);
                    if (path == Atlas) { variantCells++; ids.Add(sprite); }
                    else if (path != Sheet) unexpected++;
                }
                string report = Tag + scene.name + " / " + map.name + " · 검사 대상 " + changed.Count + " · 변형 셀 " +
                    variantCells + " (" + ids.Count + "종)" + " · 경사 " + slopeCount + " · 누락 " + missing + " · 다른 시트 " + unexpected;
                bool mismatched = missing > 0 || unexpected > 0 || (installed ? variantCells != changed.Count : variantCells > 0);
                if (build && !mismatched) continue;
                if (mismatched)
                    Debug.LogWarning(report + " · 표시를 확인하세요.", map);
                else Debug.Log(report, map);
            }
            return found;
        }
    }

    // A build can read the Tilemap cache of a closed scene. Update the build copy in memory only.
    public sealed class NCStage5GroundBuildRefresh : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !scene.isLoaded || !scene.name.StartsWith("Stage5", StringComparison.Ordinal)) return;
            if (AssetDatabase.AssetPathToGUID(PathFor(2)) != TileGuids[2]) return;
            bool active = AssetDatabase.GetDependencies(PathFor(2), false).Contains(Atlas);
            NCStage5GroundTools.RefreshScene(scene, active, false, true);
        }
    }
}
