// Editor integration only. The game scripts in the two packs are optional.
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NightCastle.Tooling;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    internal static class NCEnemyFaceTools
    {
        const string D = "DragonFace", V = "DevilFace", Module = "Enemy";
        const string Packs = "Assets/Editor/NightCastleTools/Modules/EnemyFacePacks/";
        const string RestoreDir = "Tools/NCEnemyFaces/Restore/";
        const string Pending = "NC.Enemy.Face.Pending.v1";
        const string DragonHash = "ce24deeb8820693abe3a56a03376aaac8ff51a42c88343928785f465dccd10f1";
        const string DevilHash = "ce2ff60ac948305b99bd16b283f12630a6627ef2d671a9ad634cdb1240378135";
        const string OldCheck = "Assets/NightCastle/DragonFace/Editor/DragonFaceCheck.cs";
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        [NCCommand("enemy.dragonface.check", Module, "DragonFace · 설치 상태 및 연결 검사",
            NCTab.Routine, NCAction.Check, "원본과 기존 배포본을 구분하고 설치된 브레스 4종과 발사 이벤트를 검사합니다.", 30, State = nameof(DragonOn))]
        static void DragonCheck() => Run(D, null);
        [NCCommand("enemy.devilface.check", Module, "DevilFace · 설치 상태 및 연결 검사",
            NCTab.Routine, NCAction.Check, "설치 전 충돌 여부, 설치 후 얼굴과 칼날 4종 및 실제 발사 시간을 검사합니다.", 40, State = nameof(DevilOn))]
        static void DevilCheck() => Run(V, null);

        [NCCommand("enemy.dragonface.install", Module, "DragonFace 설치 · 이전판 전환",
            NCTab.Maintenance, NCAction.Change, "원본 11개를 백업하고 브레스 4종을 설치합니다. 이전 ZIP이 적용된 경우 기존 전용 메뉴를 정리하고 복원본을 등록합니다.", 30, State = nameof(DragonOn))]
        static void DragonInstall() => Run(D, true);
        [NCCommand("enemy.dragonface.remove", Module, "DragonFace 해제 · 원본 복원",
            NCTab.Maintenance, NCAction.Remove, "설치한 DragonFace 파일만 해제하고 원본 11개를 복원합니다. 이전 ZIP도 지원합니다.", 31)]
        static void DragonRemove() => Run(D, false);
        [NCCommand("enemy.devilface.install", Module, "DevilFace 설치",
            NCTab.Maintenance, NCAction.Change, "원본 6개를 백업하고 악마상과 회전 칼날 4종을 설치합니다. 부메랑 풀과 공격 판정은 유지합니다.", 40, State = nameof(DevilOn))]
        static void DevilInstall() => Run(V, true);
        [NCCommand("enemy.devilface.remove", Module, "DevilFace 해제 · 원본 복원",
            NCTab.Maintenance, NCAction.Remove, "설치한 DevilFace 파일만 해제하고 설치 직전의 PNG 4개, 프리팹, 스크립트를 복원합니다.", 41)]
        static void DevilRemove() => Run(V, false);

        static string Backup(string name) => RestoreDir + name + ".zip";
        static string Home(string name) => "Assets/NightCastle/" + name;
        static bool DragonOn() => Present(D);
        static bool DevilOn() => Present(V);
        static bool Present(string name) => File.Exists(Backup(name)) || Directory.Exists(Home(name));

        static void Run(string name, bool? install)
        {
            try
            {
                var plan = new Pack(name);
                if (install == null)
                {
                    string verdict = plan.Active
                        ? (name == D ? NCEnemyFaceChecks.Dragon() : NCEnemyFaceChecks.Devil())
                        : name + " · 미설치. 원본과 GUID 검사 통과";
                    if (plan.Legacy) verdict += "\n이전 배포본입니다. 설치 · 복구에서 이전판 전환 또는 해제를 실행하세요.";
                    Note(verdict);
                    return;
                }
                if (plan.Active == install.Value && !(plan.Legacy && install.Value))
                {
                    Note(name + (plan.Active ? " · 이미 설치되어 있습니다." : " · 이미 해제되어 있습니다."));
                    return;
                }
                plan.Apply(install.Value);
                Debug.Log("[NC Enemy] " + name + (install.Value ? " 설치 기록 완료 · " + Backup(name) : " 원본 복원 기록 완료"));
            }
            catch (OperationCanceledException ex) { Debug.Log("[NC Enemy] " + ex.Message); }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) throw;
                EditorUtility.DisplayDialog("NC Tools · Enemy", name + " 작업 실패\n" + e.Message + "\n자세한 내용은 Console을 확인하세요.", "확인");
            }
        }

        static void Note(string text)
        {
            Debug.Log("[NC Enemy] " + text);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("NC Tools · Enemy", text, "확인");
        }

        // Verification is read-only and continues across the script compilation/domain reload.
        [InitializeOnLoadMethod]
        static void Resume()
        {
            if (SessionState.GetString(Pending, "") != "") EditorApplication.delayCall += Finish;
        }
        static void Finish()
        {
            string command = SessionState.GetString(Pending, "");
            if (command.Length == 0) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Finish;
                return;
            }
            SessionState.EraseString(Pending);
            string name = command.Substring(1);
            if (Present(name) != (command[0] == '+'))
            {
                Debug.LogError("[NC Enemy] 설치 상태 확인 필요 · " + name);
                return;
            }
            Run(name, null);
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        static string Digest(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        static string Hash(string path, byte[] data)
        {
            if (path.EndsWith(".png", StringComparison.Ordinal)) return Digest(data);
            string text = Utf8.GetString(data).TrimStart('\uFEFF').Replace("\r\n", "\n");
            return Digest(Utf8.GetBytes(string.Join("\n", text.Split('\n').Select(line => line.TrimEnd())).TrimEnd()));
        }
        static string GuidIn(byte[] meta)
        {
            var row = Utf8.GetString(meta).Split('\n').FirstOrDefault(s => s.StartsWith("guid: ", StringComparison.Ordinal));
            Require(row != null && row.Trim().Length == 38, "GUID 형식 확인 필요");
            return row.Substring(6).Trim();
        }
        static Dictionary<string, byte[]> Open(byte[] archive)
        {
            using var memory = new MemoryStream(archive, false);
            using var zip = new ZipArchive(memory, ZipArchiveMode.Read);
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            Require(zip.Entries.Count < 120, "패키지 항목 수 오류");
            foreach (var item in zip.Entries)
            {
                string path = item.FullName;
                Require(!path.Contains("..") && !path.Contains("\\") && !path.Contains(":") &&
                    !path.StartsWith("/") && item.Length > 0 && item.Length < 2 * 1024 * 1024, path);
                using var input = item.Open();
                byte[] data = new byte[(int)item.Length];
                for (int i = 0; i < data.Length;)
                {
                    int n = input.Read(data, i, data.Length - i);
                    if (n == 0) throw new EndOfStreamException(path);
                    i += n;
                }
                Require(input.ReadByte() == -1, path);
                files.Add(path, data);
            }
            return files;
        }

        static byte[] Zip(Dictionary<string, byte[]> files)
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
                foreach (var pair in files)
                {
                    using var output = zip.CreateEntry(pair.Key, System.IO.Compression.CompressionLevel.Optimal).Open();
                    output.Write(pair.Value, 0, pair.Value.Length);
                }
            return stream.ToArray();
        }

        // Only paths from the embedded, pinned manifest may be destinations.
        sealed class Pack
        {
            readonly string name;
            internal readonly bool Active, Legacy;
            readonly Dictionary<string, byte[]> original = new Dictionary<string, byte[]>();
            readonly Dictionary<string, byte[]> incoming = new Dictionary<string, byte[]>();
            readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>();
            readonly List<string> oldMenu = new List<string>();
            readonly List<string> folders = new List<string>();

            internal Pack(string name)
            {
                this.name = name;
                byte[] raw = File.ReadAllBytes(Packs + name + ".zip");
                Require(Digest(raw) == (name == D ? DragonHash : DevilHash), "배포 ZIP 버전 또는 무결성 확인 필요 · " + name);
                var zip = Open(raw);
                string backup = Backup(name);
                Active = Present(name);
                bool saved = File.Exists(backup);
                Legacy = name == D && Active && (!saved || File.Exists(OldCheck));
                Require(!Active || saved || Legacy, "복원본을 찾을 수 없습니다 · " + backup);
                var savedBytes = saved ? File.ReadAllBytes(backup) : null;
                var restore = saved ? Open(savedBytes) : null;
                before.Add(backup, savedBytes);
                foreach (var line in Utf8.GetString(zip["Catalog.tsv"]).Split('\n'))
                {
                    if (line.Length == 0) continue;
                    string[] col = line.Split('\t');
                    string role = col[0], path = col[1], hash = col[2], guid = col[3];
                    Require(path.StartsWith("Assets/", StringComparison.Ordinal) && !path.Contains("..") &&
                        !path.Contains("\\") && !path.Contains(":"), path);
                    byte[] local = File.Exists(path) ? File.ReadAllBytes(path) : null;
                    before.Add(path, local);
                    if (role == "legacy")
                    {
                        if (local == null) continue;
                        Require(Legacy && Hash(path, local) == hash, "이전 메뉴에 별도 수정이 있습니다 · " + path);
                        oldMenu.Add(path);
                        if (path.EndsWith("/Editor.meta")) folders.Add(path.Substring(0, path.Length - 5));
                        continue;
                    }
                    Require(role == "replace" || role == "add", path);
                    var incomingBytes = zip[path];
                    incoming.Add(path, incomingBytes);
                    if (role == "replace")
                    {
                        Require(local != null && File.Exists(path + ".meta") &&
                                GuidIn(File.ReadAllBytes(path + ".meta")) == guid, "기존 파일 또는 GUID 불일치 · " + path);
                        byte[] prior;
                        if (!Active) prior = local;
                        else if (saved)
                        {
                            Require(restore.TryGetValue(path, out prior), "복원본 항목 누락 · " + path);
                        }
                        else prior = zip["Original/" + path];
                        Require(Hash(path, prior) == hash, "원본 버전 불일치 · Git LFS 또는 로컬 수정 확인 · " + path);
                        original.Add(path, prior);
                    }
                    else
                    {
                        Require(!Directory.Exists(path), "파일 위치에 폴더가 있습니다 · " + path);
                        if (!Active) Require(local == null, "추가 경로 충돌 · " + path);
                        if (path.EndsWith(".meta", StringComparison.Ordinal))
                        {
                            string asset = path.Substring(0, path.Length - 5);
                            string owner = AssetDatabase.GUIDToAssetPath(GuidIn(incomingBytes));
                            Require(string.IsNullOrEmpty(owner) || owner == asset, "GUID 충돌 · " + owner);
                            if (!zip.ContainsKey(asset)) folders.Add(asset);
                        }
                    }
                    if (Active && (local == null || Hash(path, local) != Hash(path, incomingBytes)))
                    {
                        Require(!Legacy && saved && local != null && path.EndsWith(".png", StringComparison.Ordinal),
                            "설치본 누락 또는 로컬 변경 발견 · " + path);
                        NCManualPng.Validate(path, local, incomingBytes);
                        Debug.Log("[NC Enemy] 수동 편집 유지 · " + path);
                    }
                }
                Require(original.Count == (name == D ? 11 : 6) && (!saved || restore.Count == original.Count),
                    "복원본 파일 수 확인 필요 · " + name);
                string dir = Home(name);
                if (Directory.Exists(dir))
                    foreach (var entry in Directory.EnumerateFileSystemEntries(dir, "*", SearchOption.AllDirectories))
                    {
                        string path = entry.Replace('\\', '/');
                        Require(before.ContainsKey(path) || folders.Contains(path), "보호할 별도 파일이 있습니다 · " + path);
                    }
            }

            internal void Apply(bool install)
            {
                var writes = new Dictionary<string, byte[]>();
                string restore = Backup(name);
                if (install && !File.Exists(restore)) writes.Add(restore, Zip(original));
                if (install && !Active)
                    foreach (var x in incoming) writes.Add(x.Key, x.Value);
                if (!install)
                {
                    foreach (string path in incoming.Keys)
                        writes.Add(path, original.TryGetValue(path, out var old) ? old : null);
                }
                foreach (string path in oldMenu) writes.Add(path, null);
                if (!install && File.Exists(restore)) writes.Add(restore, null);

                if (install && !Active) NCManualPng.Offer(name, writes, incoming);
                if (!install) NCManualPng.Archive(name, before, incoming);
                foreach (var change in writes)
                {
                    var previous = before[change.Key];
                    Require(previous == null ? !File.Exists(change.Key) :
                        File.Exists(change.Key) && File.ReadAllBytes(change.Key).SequenceEqual(previous),
                        "검사 후 파일이 바뀌었습니다 · " + change.Key);
                    if (previous != null) Require((File.GetAttributes(change.Key) & FileAttributes.ReadOnly) == 0,
                        "읽기 전용 · " + change.Key);
                }
                var history = new Stack<string>();
                AssetDatabase.StartAssetEditing();
                try
                {
                    // Read back the original bytes on disk before the first asset changes.
                    if (install)
                    {
                        if (writes.TryGetValue(restore, out var backupData))
                        {
                            history.Push(restore);
                            Write(restore, backupData);
                        }
                        var restored = Open(File.ReadAllBytes(restore));
                        Require(original.All(x => restored[x.Key].SequenceEqual(x.Value)), "백업 검증 실패");
                    }
                    foreach (var change in writes)
                    {
                        if (change.Key == restore) continue;
                        history.Push(change.Key);
                        Write(change.Key, change.Value);
                    }
                    CleanEmptyFolders();
                    if (!install && writes.ContainsKey(restore))
                    {
                        history.Push(restore);
                        Write(restore, null);
                    }
                    SessionState.SetString(Pending, (install ? "+" : "-") + name);
                }
                catch (Exception failure)
                {
                    var errors = new List<string>();
                    while (history.Count > 0)
                    {
                        string path = history.Pop();
                        try { Write(path, before[path]); }
                        catch (Exception ex) { errors.Add(path + " · " + ex.Message); }
                    }
                    CleanEmptyFolders();
                    if (errors.Count > 0)
                        throw new IOException("원상 복구 확인 필요 · " + string.Join("\n", errors), failure);
                    throw;
                }
                finally { AssetDatabase.StopAssetEditing(); }
                EditorApplication.delayCall += Finish;
                AssetDatabase.Refresh();
            }

            static void Write(string path, byte[] data)
            {
                if (data == null)
                {
                    if (File.Exists(path)) File.Delete(path);
                    return;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, data);
                Require(File.ReadAllBytes(path).SequenceEqual(data), "기록 검증 실패 · " + path);
            }
            void CleanEmptyFolders()
            {
                foreach (var dir in folders.OrderByDescending(x => x.Length))
                    if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                        Directory.Delete(dir);
            }
        }
    }
}

