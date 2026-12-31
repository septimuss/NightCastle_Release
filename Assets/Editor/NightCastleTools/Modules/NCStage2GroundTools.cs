// Night Castle / Stage 2 Ground C 1.1.0  ·  Unity 6000.3
// Editor only. The installer preserves GUIDs and does not write scene files.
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
using static NightCastle.EditorTools.NCStage2GroundData;

namespace NightCastle.EditorTools
{
    // The write targets are fixed. Archive names are never used as filesystem paths.
    internal sealed class NCStage2GroundData
    {
        internal const string Folder = "Assets/Tilemaps/Stage2_Ground/";
        internal const string Rule = Folder + "Stage2_Ground_RuleTile.asset";
        internal const string Sheet = "Assets/Resources/Images/Environment/Tile/tile_stage2_ground.png";
        internal const string Atlas = Folder + "NCStage2GroundVariants.png";
        internal const string Edges = Folder + "NCStage2GroundEdges.png";
        internal const string EdgeGuid = "f177e16d5a9fed36d5a6cd9a84f8695f";
        internal const long EdgeFirst = 1840210001L;
        internal const int Original = 0, Classic = 1, Rough = 2;
        internal const string RuleGuid = "e1e5914a8256a9249be42b16729de903";
        internal const string SheetGuid = "b32ab3653455fb84c8b768e18a4efdfa";
        internal const string AtlasGuid = "3125d94faff239f4bb48283a146943c8";
        internal const string Pack = "Assets/Editor/NightCastleTools/Modules/NCStage2GroundPack.bytes";
        const string PackHash = "646717e99751fe918df76049106acb26a143cbd6fa1a22b9a3f9b0ddb5bc71a0";
        const string RuleMetaHash = "fcffa88af95556c40026743859a056a94b9c87818aa5d1156ebd2dcb76079bc6";
        const string SheetMetaHash = "685829ba5c2bb31413ffd535e0d0c5b6b36c91996bb47d2be849399d858f1ef2";
        const string BackupRoot = "Library/NightCastle/Stage2Ground/C-1.1.0/";
        internal const string TileScript = Folder + "NCStage2GroundTile.cs";
        internal const string RuleScript = Folder + "NCStage2GroundRuleTile.cs";
        internal const string TileScriptGuid = "445e41834903f7fc7c6a7ca301152537";
        internal const string RuleScriptGuid = "8b3504d4de9d7b1b9511e6eefc5e7564";
        internal const string PackGuid = "0d88eec717164aada345e14115085bf1";
        const string TileScriptHash = "c06ecca5dad9c48dcc7dcef4ba6bdb3e6df41369c2df11387e1082e5e623f0d9";
        const string RuleScriptHash = "acdc0eca8ac617cfed5a4694044513153fd3d1e6425fe5e3bc3b2b420d85faa9";
        // Four sprites (9..12) occur only in the RuleTile and have no manual .asset.
        internal static readonly string[] TileGuids = {
            "3afcba97be2db4542878ea873d4baf20",
            "22521c6a1c63c814eb4add04fd79bbf1",
            "67472ef25fb542847bb1391f5d7e5fc4",
            "97b52f24c3d399e4a945b99ffefae533",
            "aa228a42c6e9ad34c96b525733946492",
            "09a8825a6d4f3e045ab94f6a82545673",
            "943526044f3363f4394aebf3506c9ca0",
            "0e673fd8777630746b82086d2fa177b7",
            "4859b67ae58ab374fb43fb4905e56300",
            null,
            null,
            null,
            null,
            "77b5a75b540b0d04289daee40c496f7c",
            "04593710352f08044ace032f07a19c12",
            "ce182de9a1554eb42aadefdf09957fcd",
            "38c2605ca2746504897c275862334320",
            "372b8fe97ce5022438ab9892789049bc"
        };
        internal static readonly int[] Manual = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 13, 14, 15, 16, 17 };
        internal static readonly int[] Flat = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 15, 16, 17 };
        internal static string PathFor(int i) => Folder + "tile_stage2_ground_" + i + ".asset";
        static readonly string[] Paths = new[] { Sheet, Rule }.Concat(Flat.Select(PathFor))
            .Concat(new[] { Atlas, Atlas + ".meta", Edges, Edges + ".meta" }).ToArray();
        static readonly string[] Entries = new[] { "original.png", "original.asset", "base.png", "v1.asset", "atlas.png", "atlas.png.meta", "edges.png", "edges.png.meta", "edge_rule.asset" }
            .Concat(Flat.SelectMany(i => new[] { "tile_" + i + ".asset", "manual_" + i + ".asset", "edge_" + i + ".asset" })).ToArray();
        static readonly UTF8Encoding Text = new UTF8Encoding(false, true);
        readonly Dictionary<string, byte[]> payload = new Dictionary<string, byte[]>();
        readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
        internal readonly int Style;
        internal readonly bool HasAtlas, HasEdges;
        internal bool Installed => Style != Original;
        static string RuleName(int style) => style == Rough ? "edge_rule.asset" : style == Classic ? "v1.asset" : "original.asset";
        static string TileName(int style, int slot) => (style == Rough ? "edge_" : style == Classic ? "manual_" : "tile_") + slot + ".asset";
        const string TagArt = "[NC Tools] 수동 편집 유지 · ";

        internal static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("[Stage 2 Ground] " + error);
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
        static readonly int[] Slopes = { 13, 14 };
        static readonly string[] SlopeHashes = {
            "613c11a52ee34d603eb1d92f9f879c944d0bfafaf8e1f6de8c05822d8aee0bb9",
            "76330949ecf0a1276017359ba284fce90c66a5c7d33d085041619b1693c215f8"
        };
        static void CheckMetas()
        {
            Require(Hash(Text.GetBytes(Canon(Read(TileScript)))) == TileScriptHash, "지원 코드 변경 · " + TileScript);
            Require(Hash(Text.GetBytes(Canon(Read(RuleScript)))) == RuleScriptHash, "지원 코드 변경 · " + RuleScript);
            for (int i = 0; i < Slopes.Length; i++)
            {
                string p = PathFor(Slopes[i]);
                Require(Hash(Text.GetBytes(Canon(Read(p)))) == SlopeHashes[i], "경사 타일 설정 변경 · " + p);
            }
            foreach (string p in new[] { Sheet, Rule })
                Require(Hash(Text.GetBytes(Canon(Read(p + ".meta")))) == (p == Rule ? RuleMetaHash : SheetMetaHash),
                    "메타데이터가 기준본과 다릅니다 · " + p + ".meta");
        }
        internal NCStage2GroundData()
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
            foreach (var path in Paths) before.Add(path, Read(path, path == Atlas || path == Atlas + ".meta" || path == Edges || path == Edges + ".meta"));
            // Read installation state from the tile definitions, even if the PNG was re-painted.
            string definition = Canon(before[Rule]);
            Style = definition == Canon(payload[RuleName(Rough)]) ? Rough :
                definition == Canon(payload[RuleName(Classic)]) ? Classic : Original;
            Require(definition == Canon(payload[RuleName(Style)]), "규칙이 수정되었거나 설치 상태가 다릅니다 · " + Rule);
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
                Require(Canon(before[p]) == Canon(payload[TileName(Style, i)]),
                    "일반 타일이 수정되었거나 버전이 다릅니다 · " + p);
            }
            HasAtlas = CheckPair(Atlas, "atlas.png", Installed);
            HasEdges = CheckPair(Edges, "edges.png", Style == Rough);
        }

        bool CheckPair(string path, string key, bool required)
        {
            var png = before[path];
            var info = before[path + ".meta"];
            if (png == null && info == null && !required) return false;
            Require(png != null && info != null, "시트 또는 메타 누락 · " + path);
            Require(Canon(info) == Canon(payload[key + ".meta"]), "시트 메타 충돌 · " + path + ".meta");
            if (!Same(png, payload[key]))
            {
                NCManualPng.Validate(path, png, payload[key]);
                Debug.Log(TagArt + path);
            }
            return true;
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
        internal string Apply(int target, bool keepAtlas, bool keepEdges, Action<int, bool, bool> importAndCheck)
        {
            Require(target >= Original && target <= Rough, "대상 버전 불일치");
            if (Style == target) return null;
            bool install = target != Original;
            bool targetAtlas = install || (HasAtlas && keepAtlas);
            bool targetEdges = target == Rough || (HasEdges && keepEdges);
            var after = new Dictionary<string, byte[]>
            {
                [Sheet] = install ? (Installed ? before[Sheet] : payload["base.png"]) : payload["original.png"],
                [Rule] = LocalText(payload[RuleName(target)], before[Rule]),
                [Atlas] = targetAtlas ? (before[Atlas] ?? payload["atlas.png"]) : null,
                [Atlas + ".meta"] = targetAtlas ? (before[Atlas + ".meta"] ?? payload["atlas.png.meta"]) : null,
                [Edges] = targetEdges ? (before[Edges] ?? payload["edges.png"]) : null,
                [Edges + ".meta"] = targetEdges ? (before[Edges + ".meta"] ?? payload["edges.png.meta"]) : null
            };
            foreach (int i in Flat)
            {
                string p = PathFor(i);
                after[p] = LocalText(payload[TileName(target, i)], before[p]);
            }
            var art = new Dictionary<string, byte[]> { [Sheet] = payload["base.png"], [Atlas] = payload["atlas.png"] };
            var contours = new Dictionary<string, byte[]> { [Edges] = payload["edges.png"] };
            if (install && !Installed) NCManualPng.Offer("Stage2Ground", after, art);
            if (target == Rough && !HasEdges) NCManualPng.Offer("Stage2GroundEdges", after, contours);
            if (!install && Installed) NCManualPng.Archive("Stage2Ground", before, art);
            if (HasEdges && !targetEdges) NCManualPng.Archive("Stage2GroundEdges", before, contours);
            CheckMetas();
            foreach (string path in Paths)
            {
                Require(Same(Read(path, true), before[path]), "작업 중 변경 감지 · " + path);
                if (!Same(after[path], before[path]) && before[path] != null)
                    Require((File.GetAttributes(path) & FileAttributes.ReadOnly) == 0, "읽기 전용 · " + path);
            }
            string dir = Snapshot();
            string[] order = target > Style ? Paths.Reverse().ToArray() : Paths;
            var written = new Stack<string>();
            try
            {
                foreach (string p in order)
                {
                    if (Same(after[p], before[p])) continue;
                    Put(p, after[p], before[p]);
                    written.Push(p);
                }
                importAndCheck(target, targetAtlas, targetEdges);
                var saved = new NCStage2GroundData();
                Require(saved.Style == target && saved.HasAtlas == targetAtlas && saved.HasEdges == targetEdges, "파일 상태 검증 실패");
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
                        bool normalized = (p == Atlas + ".meta" || p == Edges + ".meta") && before[p] == null && now != null &&
                            Canon(now).Split('\n').Contains("guid: " + (p == Atlas + ".meta" ? AtlasGuid : EdgeGuid));
                        Require(normalized || Same(now, after[p]), "외부 변경 감지 · " + p);
                        Put(p, before[p], now);
                    }
                    catch (Exception ex) { errors.Add(p + " · " + ex.Message); }
                }
                try { importAndCheck(Style, HasAtlas, HasEdges); }
                catch (Exception ex) { errors.Add(ex.Message); }
                string state = errors.Count == 0 ? "작업 전 상태 복원 완료" : "복원 확인 필요 · " + string.Join(" / ", errors);
                throw new InvalidOperationException(failure.Message + "\n" + state + "\n백업 · " + dir, failure);
            }
        }
    }

    internal static class NCStage2GroundTools
    {
        const string Module = "Scene", Tag = "[NC / Stage 2 Ground] ";
        const int Variants = 60;
        const long FirstId = 1840200001L;
        // Rule corners 9 and 10 use the exact same stone cap as slot 1.
        static readonly int[] Groups = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 11, 12, 15, 16, 17 };
        static readonly int[] Cells = { 0, 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14, 15, 3, 7, 16, 17, 18 };
        static readonly long[] SpriteIds = {
            1327683558L, 379062251L, -954479512L, -1661107470L, 1143906274L, 455990954L,
            942837512L, 1555123335L, 1829496954L, -911600468L, -400056893L, -2012029007L,
            -462526059L, 510484906L, 2044020242L, -2079705862L, -426314411L, -446998568L
        };
        static int Group(int slot) => slot == 9 || slot == 10 ? 1 : Array.IndexOf(Groups, slot);

        [InitializeOnLoadMethod]
        static void Listen()
        {
            EditorSceneManager.sceneOpened -= OnOpened;
            EditorSceneManager.sceneOpened += OnOpened;
            EditorApplication.playModeStateChanged -= OnMode;
            EditorApplication.playModeStateChanged += OnMode;
            QueuePreview();
        }

        static bool IsStage2(Scene scene) => scene.isLoaded &&
            (scene.path == "Assets/Scenes/Stage2_1.unity" || scene.path == "Assets/Scenes/Stage2_2.unity");

        static void OnOpened(Scene scene, OpenSceneMode mode)
        {
            if (IsStage2(scene)) QueuePreview();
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
                    if (!IsStage2(scene)) continue;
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

        static string Label(int style) => style == Rough ? "굴곡 암벽 C 1.1" :
            style == Classic ? "직각 암벽 C 1.0" : "게임 원본";

        [NCCommand("scene.stage2.ground.check", Module, "Stage 2 지면 · 적용 전후 검사", NCTab.Routine,
            NCAction.Check, "원본, 직각 C안 또는 굴곡 C안 상태를 판별하고 타일 연결과 충돌 윤곽을 대조합니다.", 320)]
        static void Check()
        {
            var data = Inspect();
            Debug.Log(Tag + Label(data.Style) + " · 연결 검사 완료" +
                (data.Style == Rough ? " · 외곽 1,260칸의 16×16 사각 판정 확인" : " · 굴곡 적용 가능"));
        }

        [NCCommand("scene.stage2.ground.install", Module, "Stage 2 지면 · 암벽 굴곡 적용", NCTab.Maintenance,
            NCAction.Change, "C 1.0 또는 원본에서 굴곡 암벽으로 전환합니다. 발판 상단과 두 경사면을 보존하고 외곽 판정을 검사합니다.", 320)]
        static void Install() => Change(Rough);

        [NCCommand("scene.stage2.ground.classic", Module, "Stage 2 지면 · 직각 C안으로 전환", NCTab.Maintenance,
            NCAction.Change, "이끼 낀 암벽을 유지하고 C 1.0의 직각 외곽으로 전환합니다. 원본 상태에서도 설치할 수 있습니다.", 321)]
        static void ClassicGround() => Change(Classic);

        [NCCommand("scene.stage2.ground.restore", Module, "Stage 2 지면 해제 · 원본 복원", NCTab.Maintenance,
            NCAction.Remove, "C안 전체를 해제하고 게임 원본을 복원합니다. 외부에서 직접 참조하는 시트는 보존합니다.", 322)]
        static void Restore() => Change(Original);

        [NCCommand("scene.stage2.ground.test", Module, "Stage 2 지면 · 열린 맵 검사", NCTab.Test,
            NCAction.Check, "현재 씬의 지면을 갱신하고 외곽 방향, 스프라이트 좌표, 물리 윤곽과 누락을 검사합니다.", 320, CleanScenes = true)]
        static void Test()
        {
            var data = Inspect();
            if (OpenMaps(data.Installed, true) == 0)
                Debug.LogWarning(Tag + "해당 지면이 없습니다. Stage2_1 또는 Stage2_2 씬을 열어 검사하세요.");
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

        static NCStage2GroundData Inspect()
        {
            var data = new NCStage2GroundData();
            Verify(data.Style, data.HasAtlas, data.HasEdges, true);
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
        static Sprite[] ReadSprites(bool variants)
        {
            string path = variants ? Atlas : Sheet;
            string guid = variants ? AtlasGuid : SheetGuid;
            int count = variants ? Groups.Length * Variants : SpriteIds.Length;
            int columns = variants ? 20 : 4;
            int height = variants ? 672 : 80;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Require(texture != null && texture.width == columns * 16 && texture.height == height &&
                texture.filterMode == FilterMode.Point && texture.mipmapCount == 1 &&
                importer != null && importer.textureCompression == TextureImporterCompression.Uncompressed,
                "크기, 필터 또는 압축 설정 불일치 · " + path);
            var result = new Sprite[count];
            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
            {
                long id = Id(sprite, guid, path);
                int index = variants ? checked((int)(id - FirstId)) : Array.IndexOf(SpriteIds, id);
                Require(index >= 0 && index < count && result[index] == null, "서브 스프라이트 ID 중복 또는 변경 · " + path);
                int cell = variants ? index : Cells[index];
                Require(sprite.rect.x == cell % columns * 16 && sprite.rect.y == height - 16 - cell / columns * 16,
                    "슬라이스 위치 불일치 · " + sprite.name);
                result[index] = sprite;
            }
            Require(result.All(s => s != null), "슬라이스 누락 · " + path);
            return result;
        }

        static Type ScriptClass(string path, string expected)
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            var type = script != null ? script.GetClass() : null;
            Require(type != null && type.FullName == "NightCastle.Ground." + expected, "지원 코드 임포트 오류 · " + path);
            return type;
        }

        static void CheckVariants(SerializedObject data, int slot, Sprite[] images, string path)
        {
            var refs = data.FindProperty("variants");
            int required = (slot < 0 ? 13 : 1) * Variants;
            Require(refs != null && refs.isArray && refs.arraySize == required, "변형 개수 불일치 · " + path);
            for (int j = 0; j < required; ++j)
            {
                int index = Group(slot < 0 ? j / Variants : slot) * Variants + j % Variants;
                Require(refs.GetArrayElementAtIndex(j).objectReferenceValue == images[index],
                    "변형 참조 불일치 · " + path + " · " + j);
            }
        }

        // The extra two pixels per side are rendering space. Every imported polygon
        // must be the original 16x16 cell at 16 PPU, independent of the PNG alpha.
        static Sprite[] ReadEdges()
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Edges);
            var importer = AssetImporter.GetAtPath(Edges) as TextureImporter;
            Require(t != null && t.width == 400 && t.height == 1260 && t.filterMode == FilterMode.Point &&
                t.mipmapCount == 1 && importer != null && importer.textureCompression == TextureImporterCompression.Uncompressed,
                "외곽 시트 임포트 설정 확인 · " + Edges);
            var all = new Sprite[1260];
            var points = new List<Vector2>(4);
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(Edges).OfType<Sprite>())
            {
                bool valid = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string g, out long id);
                int n = checked((int)(id - EdgeFirst));
                Require(valid && g == EdgeGuid && n >= 0 && n < all.Length && all[n] == null &&
                    s.pixelsPerUnit == 16f && s.pivot.x == 10f && s.pivot.y == 10f &&
                    s.rect.width == 20f && s.rect.height == 20f && s.rect.x == 20 * (n % 20) &&
                    s.rect.y == 1240 - 20 * (n / 20), "외곽 슬라이스 불일치 · " + s.name);
                Require(s.GetPhysicsShapeCount() == 1, "외곽 충돌 윤곽 누락 또는 중복 · " + s.name);
                points.Clear();
                s.GetPhysicsShape(0, points);
                Require(points.Count == 4, "외곽 사각형의 꼭짓점 수 불일치 · " + s.name);
                int corners = 0;
                for (int i = 0; i < 4; ++i)
                {
                    Vector2 p = points[i], next = points[(i + 1) % 4];
                    Require(Math.Abs(Math.Abs(p.x) - .5f) < .00001f && Math.Abs(Math.Abs(p.y) - .5f) < .00001f &&
                        (Math.Abs(p.x - next.x) < .00001f || Math.Abs(p.y - next.y) < .00001f),
                        "충돌 사각형 크기 또는 위치 불일치 · " + s.name);
                    corners |= 1 << ((p.x > 0f ? 1 : 0) + (p.y > 0f ? 2 : 0));
                }
                Require(corners == 15, "충돌 사각형 모서리 누락 · " + s.name);
                all[n] = s;
            }
            Require(all.All(s => s != null), "외곽 타일 누락 · " + Edges);
            return all;
        }

        static int FirstGroup(int slot)
        {
            switch (slot)
            {
                case 0: return 7;
                case 1: return 10;
                case 2: return 11;
                case 15: return 14;
                case 16: return 17;
                case 17: return 18;
                default: return 0;
            }
        }
        static int GroupCount(int slot) => slot < 0 ? 14 : FirstGroup(slot) == 0 ? 7 :
            slot == 1 || slot == 16 ? 1 : 3;

        static bool AcceptsGroup(int slot, int group) =>
            group >= FirstGroup(slot) && group < FirstGroup(slot) + GroupCount(slot);

        static readonly int[] OpenMasks = { 1, 2, 3, 4, 5, 6, 7, 1, 4, 5, 4, 2, 4, 6, 1, 4, 5, 4, 2, 4, 6 };

        static bool OpenSideMatches(Tilemap map, Vector3Int pos, int group)
        {
            int mask = OpenMasks[group];
            return ((mask & 1) == 0 || map.GetTile(pos + Vector3Int.left) == null)
                && ((mask & 2) == 0 || map.GetTile(pos + Vector3Int.right) == null)
                && ((mask & 4) == 0 || map.GetTile(pos + Vector3Int.down) == null);
        }

        static void CheckEdges(SerializedObject data, int slot, Sprite[] images, string path)
        {
            var list = data.FindProperty("edges");
            int count = GroupCount(slot) * Variants;
            Require(list != null && list.isArray && list.arraySize == count &&
                (slot < 0 || data.FindProperty("edgeSlot").intValue == slot), "외곽 배치 불일치 · " + path);
            int start = FirstGroup(slot) * Variants;
            for (int i = 0; i < count; ++i)
                Require(list.GetArrayElementAtIndex(i).objectReferenceValue == images[start + i],
                    "외곽 참조 불일치 · " + path + " · " + i);
        }

        static void Verify(int style, bool atlas, bool hasEdges, bool dirty)
        {
            bool installed = style != Original;
            Identity(Edges, EdgeGuid, hasEdges, dirty);
            Require(style != Rough || hasEdges, "외곽 시트 누락 · " + Edges);
            var edgeImages = hasEdges ? ReadEdges() : null;

            Identity(Pack, PackGuid, true, dirty);
            Identity(TileScript, TileScriptGuid, true, dirty);
            Identity(RuleScript, RuleScriptGuid, true, dirty);
            Identity(Sheet, SheetGuid, true, dirty);
            Identity(Rule, RuleGuid, true, dirty);
            Identity(Atlas, AtlasGuid, atlas, dirty);
            var tileClass = ScriptClass(TileScript, "NCStage2GroundTile");
            var ruleClass = ScriptClass(RuleScript, "NCStage2GroundRuleTile");
            var sheet = ReadSprites(false);
            var images = atlas ? ReadSprites(true) : null;
            foreach (int i in Manual)
            {
                string path = PathFor(i);
                Identity(path, TileGuids[i], true, dirty);
                var t = AssetDatabase.LoadAssetAtPath<TileAsset>(path);
                bool changed = installed && Group(i) >= 0;
                Require(t != null && t.GetType() == (changed ? tileClass : typeof(TileAsset)) &&
                    t.sprite == sheet[i] && t.colliderType == TileAsset.ColliderType.Sprite,
                    "일반 지면 타일 또는 충돌 설정 불일치 · " + path);
                if (!changed) continue;
                using (var data = new SerializedObject(t))
                {
                    CheckVariants(data, i, images, path);
                    if (style == Rough) CheckEdges(data, i, edgeImages, path);
                }
            }
            var rule = AssetDatabase.LoadAssetAtPath<TileBase>(Rule);
            Require(rule != null && (installed ? rule.GetType() == ruleClass : rule.GetType().FullName == "UnityEngine.RuleTile"),
                "RuleTile 타입 불일치 · " + Rule);
            using (var so = new SerializedObject(rule))
            {
                var list = so.FindProperty("m_TilingRules");
                Require(list != null && list.arraySize == 13, "규칙 수 불일치 · " + Rule);
                var prefab = so.FindProperty("m_DefaultGameObject").objectReferenceValue;
                Require(so.FindProperty("m_DefaultSprite").objectReferenceValue == sheet[4] &&
                    so.FindProperty("m_DefaultColliderType").intValue == 1 && prefab != null,
                    "기본 표시, 프리팹 또는 충돌 설정 불일치 · " + Rule);
                for (int i = 0; i < list.arraySize; i++)
                {
                    var r = list.GetArrayElementAtIndex(i);
                    var sprites = r.FindPropertyRelative("m_Sprites");
                    Require(r.FindPropertyRelative("m_Id").intValue == i &&
                        r.FindPropertyRelative("m_Output").intValue == 0 &&
                        r.FindPropertyRelative("m_ColliderType").intValue == 1 &&
                        r.FindPropertyRelative("m_RandomTransform").intValue == 0 &&
                        r.FindPropertyRelative("m_RuleTransform").intValue == 0 &&
                        r.FindPropertyRelative("m_GameObject").objectReferenceValue == (i == 0 ? null : prefab) &&
                        sprites.arraySize == 1 && sprites.GetArrayElementAtIndex(0).objectReferenceValue == sheet[i],
                        "지면 규칙 또는 프리팹 불일치 · " + Rule + " · " + i);
                }
                if (installed) CheckVariants(so, -1, images, Rule);
                if (style == Rough) CheckEdges(so, -1, edgeImages, Rule);
            }
            if (images == null) return;
            for (int g = 0; g < Groups.Length; ++g)
            {
                var expected = ShapeKeys(sheet[Groups[g]]);
                for (int j = 0; j < Variants; ++j)
                {
                    var image = images[g * Variants + j];
                    Require(expected.SequenceEqual(ShapeKeys(image)), "변형 타일 물리 윤곽 불일치 · " + image.name);
                }
            }
        }

        static bool OtherReferences(string atlasPath)
        {
            // A user may have painted with these sprites, or saved a Tilemap with a cached reference.
            var own = new HashSet<string>(Flat.Select(PathFor)) { Atlas, Edges, Rule };
            foreach (var p in AssetDatabase.GetAllAssetPaths())
            {
                if (!p.StartsWith("Assets/", StringComparison.Ordinal) || own.Contains(p) || !File.Exists(p)) continue;
                switch (Path.GetExtension(p).ToLowerInvariant())
                {
                    case ".png": case ".jpg": case ".wav": case ".ogg": case ".mp3":
                    case ".cs": case ".txt": case ".md": case ".bytes": continue;
                }
                if (!AssetDatabase.GetDependencies(p, false).Contains(atlasPath)) continue;
                Debug.LogWarning(Tag + "직접 참조가 있어 변형 시트를 보존합니다 · " + p);
                return true;
            }
            return false;
        }

        static void Reimport(int style, bool hasAtlas, bool hasEdges)
        {
            const ImportAssetOptions sync = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
            if (hasAtlas) AssetDatabase.ImportAsset(Atlas, sync);
            if (hasEdges) AssetDatabase.ImportAsset(Edges, sync);
            AssetDatabase.ImportAsset(Sheet, sync);
            foreach (int i in Flat) AssetDatabase.ImportAsset(PathFor(i), sync);
            AssetDatabase.ImportAsset(Rule, sync);
            if (!hasAtlas || !hasEdges) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Verify(style, hasAtlas, hasEdges, false);
        }

        static void Change(int target)
        {
            var data = Inspect();
            if (data.Style == target)
            {
                if (data.Installed) QueuePreview();
                Debug.Log(Tag + Label(target) + " 상태 확인 · 변경 없음");
                return;
            }
            var previous = ReadSprites(false).Select(ShapeKeys).ToArray();
            bool keepMain = target == Original && data.HasAtlas && OtherReferences(Atlas);
            bool keepEdges = target != Rough && data.HasEdges && OtherReferences(Edges);
            string dir;
            AssetDatabase.DisallowAutoRefresh();
            try
            {
                dir = data.Apply(target, keepMain, keepEdges, (mode, mainPresent, edgePresent) =>
                {
                    Reimport(mode, mainPresent, edgePresent);
                    var current = ReadSprites(false);
                    for (int i = 0; i < previous.Length; i++)
                        Require(previous[i].SequenceEqual(ShapeKeys(current[i])),
                            "기본 물리 윤곽 변경 · " + current[i].name);
                });
            }
            catch (OperationCanceledException ex) { Debug.Log(Tag + ex.Message); return; }
            finally { AssetDatabase.AllowAutoRefresh(); }
            Debug.Log(Tag + Label(data.Style) + " → " + Label(target) + " · 적용 및 물리 윤곽 확인 완료 · 백업 " + dir);
            if (target != Original) QueuePreview();
            try { OpenMaps(target != Original, false); }
            catch (Exception ex) { Debug.LogWarning(Tag + "파일 검증 완료. 열린 맵 검사를 다시 실행하세요 · " + ex.Message); }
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

        // Evaluate independently from the runtime type, including cells left/below the origin.
        static int ExpectedKey(Vector3Int p)
        {
            long y = -(long)p.y;
            long band = (long)Math.Floor(y / 3.0);
            int row = (int)(y - 3L * band);
            int column = (int)(((p.x + 5L * band) % 20L + 20L) % 20L);
            return row * 20 + column;
        }

        // Refresh only cells from the verified Stage 2 ground set. No SetTile / SetTiles, scene save, or prefab write.
        internal static int RefreshScene(Scene scene, bool installed, bool detail, bool build)
        {
            bool rough = installed && detail && AssetDatabase.GetDependencies(Rule, false).Contains(Edges);
            int found = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
            {
                var used = new TileBase[map.GetUsedTilesCount()];
                if (used.Length == 0) continue;
                bool groundOnly = map.GetUsedTilesNonAlloc(used) == used.Length && !build;
                var manual = new HashSet<TileBase>();
                var slots = new Dictionary<TileBase, int>();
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
                    slots[t] = slot;
                    if (slot == 13 || slot == 14) slopes.Add(t);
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
                int variantCells = 0, edgeCells = 0, missing = 0, unexpected = 0;
                var ids = new HashSet<Sprite>();
                string firstError = "";
                foreach (var pos in changed)
                {
                    var sprite = map.GetSprite(pos);
                    var tile = map.GetTile(pos);
                    if (sprite == null)
                    {
                        if (firstError.Length == 0) firstError = " · 첫 오류 " + pos;
                        missing++;
                        continue;
                    }
                    bool ok = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long id);
                    if (rough && guid == EdgeGuid && !slopes.Contains(tile))
                    {
                        long n = id - EdgeFirst;
                        int face = n >= 0 && n < 1260 ? (int)(n / Variants) : -1;
                        ok = ok && face >= 0 && n % Variants == ExpectedKey(pos) &&
                            (tile == rule ? face < 14 : AcceptsGroup(slots[tile], face)) &&
                            OpenSideMatches(map, pos, face);
                        if (ok) { edgeCells++; ids.Add(sprite); }
                    }
                    else if (installed && !slopes.Contains(tile))
                    {
                        long n = id - FirstId;
                        int group = n >= 0 && n < Groups.Length * Variants ? (int)(n / Variants) : -1;
                        ok = ok && guid == AtlasGuid && group >= 0 && n % Variants == ExpectedKey(pos)
                            && (tile == rule ? Groups[group] < 13 : group == Group(slots[tile]));
                        if (ok) { variantCells++; ids.Add(sprite); }
                    }
                    else
                    {
                        int index = Array.IndexOf(SpriteIds, id);
                        ok = ok && guid == SheetGuid && index >= 0 && (tile == rule ? index < 13 : index == slots[tile]);
                    }
                    if (ok) continue;
                    if (firstError.Length == 0) firstError = " · 첫 오류 " + pos;
                    unexpected++;
                }
                string report = Tag + scene.name + " / " + map.name + " · 규칙 셀 " + ruleCount +
                    " · 일반 타일 " + fixedCount + " · 경사 " + slopeCount + " · 외곽 " + edgeCells + " · 변형 셀 " + (variantCells + edgeCells) +
                    " (" + ids.Count + "종) · 누락 " + missing + " · 불일치 " + unexpected + firstError;
                if (missing > 0 || unexpected > 0) Debug.LogError(report, map);
                else Debug.Log(report, map);
            }
            return found;
        }
    }

    // A build can read the Tilemap cache of a closed scene. Update the build copy in memory only.
    public sealed class NCStage2GroundBuildRefresh : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || !scene.isLoaded || !File.Exists(Atlas)) return;
            if (AssetDatabase.AssetPathToGUID(Atlas) != AtlasGuid || AssetDatabase.AssetPathToGUID(Rule) != RuleGuid) return;
            NCStage2GroundTools.RefreshScene(scene, AssetDatabase.GetDependencies(Rule, false).Contains(Atlas), false, true);
        }
    }
}

