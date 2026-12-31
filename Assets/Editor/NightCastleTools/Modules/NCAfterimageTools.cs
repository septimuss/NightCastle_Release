using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NightCastle.Tooling;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    // Editor bootstrap remains available with or without the optional runtime.
    internal static class NCAfterimageTools
    {
        const string Module = "FX · Common";
        const string Pack = "Assets/Editor/NightCastleTools/Modules/NCAfterimagePack.bytes";
        const string Hash = "eae3e179694aaaeec7a4c9dde5172361940c63b16d5e238f0ebfad88a0a757b5";
        const string FX = "Assets/Scripts/FX/FXManager.cs";
        const string Original = "Original/FXManager.cs";
        const string Profile = "Assets/Resources/NC_DashAfterimages.asset";
        const string Mat = "Assets/Materials/NCAfterimage.mat";
        const string Pending = "NightCastle.Afterimages.1.Verify";
        const string Backup = "Library/NightCastleTools/Afterimages/v1/";
        const string Prefix = "[NC 잔상 1.0] ";
        static readonly string[] Targets = {
            "Assets/Resources/Prefabs/Enoch.prefab",
            "Assets/Resources/Prefabs/Enemy/ElfArcher.prefab",
            "Assets/Resources/Prefabs/WaveEnemy/1005_ElfArcher.prefab"
        };
        static readonly string[] TargetIds = { "0a09dec950df300428af8b839d064586",
            "3097c11f936de6a4091f67c03407b0ca", "def20a473e2663142bd0ee11cbbb6878" };
        static readonly string[] Legacy = { "4a2f5a51282a4594fbe98f3c9c74581f", "02678c22ed3182142b5de069c43b66f6" };

        [NCCommand("commonfx.afterimage.check", Module, "대시 잔상 적용 전 검사", NCTab.Routine, NCAction.Check,
            "패키지, 원본 코드, 에녹과 일반·웨이브 엘프 아처 프리팹을 검사합니다.", 250)]
        static void Check()
        {
            var files = ReadPack();
            bool installed = Inspect(files);
            Prefabs();
            Debug.Log(Prefix + (installed ? "설치됨" : "설치 가능") + " · Unity " + Application.unityVersion);
        }

        [NCCommand("commonfx.afterimage.install", Module, "대시 잔상 설치", NCTab.Maintenance, NCAction.Change,
            "FXManager 원본을 보관하고 현재 자세를 복제하는 대시 잔상을 설치합니다. 최초 활성 대상은 에녹과 엘프 아처입니다.", 250)]
        static void Install() => Change(true);

        [NCCommand("commonfx.afterimage.remove", Module, "대시 잔상 해제 및 원본 복원", NCTab.Maintenance, NCAction.Remove,
            "전용 파일을 회수하고 FXManager를 복원합니다. 저장한 프로필은 Library에 보관해 재설치 때 복구합니다.", 251)]
        static void Remove() => Change(false);

        [NCCommand("commonfx.afterimage.verify", Module, "대시 잔상 설치 검증", NCTab.Routine, NCAction.Check,
            "설치 파일과 셰이더, 프리팹 연결, 활성 프리셋을 확인합니다.", 251)]
        static void Verify()
        {
            Require(Inspect(ReadPack()), "미설치 상태입니다.");
            Prefabs();
            var asset = Settings();
            var settings = new SerializedObject(asset);
            var material = settings.FindProperty("sharedMaterial").objectReferenceValue as Material;
            Require(material && material.shader && AssetDatabase.GetAssetPath(material) == Mat &&
                material.shader.name == "NightCastle/Afterimage" && !ShaderUtil.ShaderHasError(material.shader),
                "머티리얼 또는 셰이더 오류 · " + Mat);
            var styles = settings.FindProperty("styles");
            Require(styles != null && styles.arraySize >= 2, "프리셋 누락 · " + Profile);
            var ids = new HashSet<string>();
            var active = new List<string>();
            for (int i = 0; i < styles.arraySize; i++)
            {
                var s = styles.GetArrayElementAtIndex(i);
                var name = s.FindPropertyRelative("name").stringValue;
                var old = s.FindPropertyRelative("legacyMaterial").objectReferenceValue;
                string id = old ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old)) : "";
                Require(id.Length > 0 && ids.Add(id), "머티리얼 누락 또는 중복 · " + name + " · " + Profile);
                if (s.FindPropertyRelative("useAfterimages").boolValue) active.Add(name);
            }
            Require(Legacy.All(ids.Contains), "에녹 또는 엘프 아처 프리셋 연결 누락 · " + Profile);
            Require(EmitterType() != null, "런타임 컴파일을 확인하세요.");
            Debug.Log(Prefix + "설치 검증 완료 · 활성 프리셋 " + string.Join(", ", active));
        }

        [NCCommand("commonfx.afterimage.settings", Module, "대시 잔상 설정 열기", NCTab.Test, NCAction.Check,
            "프로필을 선택합니다. Inspector에서 색상, 수명, 간격, 발광과 활성 대상을 바꿀 수 있습니다.", 250)]
        static void SelectProfile()
        {
            Selection.activeObject = Settings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [NCCommand("commonfx.afterimage.preview", Module, "선택 캐릭터 잔상 미리보기", NCTab.Test, NCAction.Play,
            "Hierarchy에서 선택한 캐릭터의 현재 자세를 8배 느리게 소멸시킵니다. 이동과 전투 판정은 바뀌지 않습니다.",
            251, Mode = NCMode.Play)]
        static void Preview()
        {
            var go = Selection.activeGameObject;
            Require(go && go.scene.IsValid(), "Hierarchy에서 플레이 중인 캐릭터 루트를 선택하세요.");
            var method = EmitterType()?.GetMethod("Preview", BindingFlags.Static | BindingFlags.Public);
            Require(method != null, "먼저 대시 잔상을 설치하세요.");
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(false))
                if (c && c.isActiveAndEnabled && c.GetType().Name == "FXManager" &&
                    (bool)method.Invoke(null, new object[] { c }))
                { Debug.Log(Prefix + "미리보기 · " + c.name, c); return; }
            Debug.LogWarning(Prefix + "활성 프리셋과 본체 SpriteRenderer를 확인하세요. 대시 중에는 미리보기를 실행하지 않습니다.");
        }

        static Type EmitterType() => Type.GetType("NightCastle.Afterimages.NCAfterimageEmitter, Assembly-CSharp");
        static ScriptableObject Settings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Profile);
            Require(asset && asset.GetType().FullName == "NightCastle.Afterimages.NCAfterimageProfile",
                "설치와 프로필 임포트를 확인하세요 · " + Profile);
            return asset;
        }

        static void CheckLfs(string path)
        {
            Require(File.Exists(path), "대상 파일 없음 · " + path);
            using (var input = File.OpenRead(path))
            {
                var header = new byte[48];
                int n = input.Read(header, 0, header.Length);
                Require(n > 0 && !Encoding.ASCII.GetString(header, 0, n).Contains("git-lfs.github.com"),
                    "Git LFS 실파일 필요 · " + path);
            }
        }

        static void Prefabs()
        {
            foreach (var image in new[] { "Player/enok_dash", "Enemy/enemy_09", "Enemy/enemy_09_a",
                "Enemy/enemy_09_b", "Enemy/enemy_09_c" })
                CheckLfs("Assets/Resources/Images/" + image + ".png");
            foreach (string id in Legacy)
            {
                string legacyPath = AssetDatabase.GUIDToAssetPath(id);
                Require(!string.IsNullOrEmpty(legacyPath) && AssetDatabase.LoadAssetAtPath<Material>(legacyPath),
                    "기존 잔상 머티리얼을 확인하세요 · " + id);
            }
            for (int i = 0; i < Targets.Length; i++)
            {
                string path = Targets[i];
                Require(File.Exists(path) && AssetDatabase.AssetPathToGUID(path) == TargetIds[i], "프리팹 경로 또는 GUID 불일치 · " + path);
                CheckLfs(path);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Require(root, "프리팹을 읽지 못했습니다 · " + path);
                var found = 0;
                foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!c || c.GetType().Name != "FXManager") continue;
                    var ps = new SerializedObject(c).FindProperty("dashFXParticle")?.objectReferenceValue as ParticleSystem;
                    var renderer = ps ? ps.GetComponent<ParticleSystemRenderer>() : null;
                    var mat = renderer ? renderer.sharedMaterial : null;
                    bool mapped = mat && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat)) == Legacy[Math.Min(1,i)];
                    bool body = c.GetComponentsInChildren<SpriteRenderer>(true).Any(r =>
                        r.transform == c.transform || r.name.StartsWith("Sprite_") || r.name.StartsWith("Body"));
                    if (!body) continue;
                    if (!mapped) Debug.LogWarning(Prefix + "기존 머티리얼이 달라 루트 이름 매칭 확인 필요 · " + path + " / " + c.name);
                    ++found;
                }
                Require(found > 0, "FXManager와 본체 렌더러 조합을 찾지 못했습니다 · " + path);
                Debug.Log(Prefix + path + " · 비활성 포함 잔상 후보 " + found);
            }
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(Prefix + message);
        }
        static string Digest(byte[] b)
        {
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
        }
        static string Canon(byte[] b) => Encoding.UTF8.GetString(b).TrimStart('\uFEFF').Replace("\r\n","\n").TrimEnd('\n');
        static string Id(byte[] b) => Regex.Match(Canon(b), @"(?m)^guid: ([0-9a-f]{32})$").Groups[1].Value;
        static Dictionary<string, byte[]> ReadPack()
        {
            var raw = File.ReadAllBytes(Pack);
            Require(Digest(raw) == Hash, "패키지 손상 또는 버전 불일치 · " + Pack);
            var files = new Dictionary<string, byte[]>();
            using (var zip = new ZipArchive(new MemoryStream(raw), ZipArchiveMode.Read))
                foreach (var e in zip.Entries)
                {
                    using (var stream = e.Open())
                    using (var buffer = new MemoryStream())
                    {
                        stream.CopyTo(buffer);
                        files.Add(e.FullName, buffer.ToArray());
                    }
                }
            return files;
        }

        static bool Inspect(Dictionary<string, byte[]> files)
        {
            Require(Application.unityVersion.StartsWith("6000."), "Unity 6용 패키지입니다.");
            Require(File.Exists(FX) && AssetDatabase.AssetPathToGUID(FX) == "d73dd7e23e80bd649b2cd4f55fad7600", "원본 경로 또는 GUID 불일치 · " + FX);
            var source = Canon(File.ReadAllBytes(FX));
            bool installed = source == Canon(files[FX]);
            Require(installed || source == Canon(files[Original]), "원본 버전이 다르거나 수동 수정됨 · " + FX);
            foreach (var pair in files)
            {
                var path = pair.Key;
                if (path == Original || path == FX) continue;
                Require(File.Exists(path) == installed && !Directory.Exists(path), "경로 충돌 또는 누락 · " + path);
                if (path.EndsWith(".meta", StringComparison.Ordinal))
                {
                    string id = Id(pair.Value);
                    string other = AssetDatabase.GUIDToAssetPath(id);
                    string target = path.Substring(0, path.Length-5);
                    Require(id.Length == 32 && (string.IsNullOrEmpty(other) || other == target), "GUID 충돌 · " + target + " / " + other);
                    if (installed)
                        Require(Id(File.ReadAllBytes(path)) == id && AssetDatabase.AssetPathToGUID(target) == id,
                            "설치 GUID 변경 · " + path);
                }
                if (!installed) continue;
                var bytes = File.ReadAllBytes(path);
                if (path == Profile)
                    Require(Canon(bytes).Contains("guid: " + Id(files["Assets/Scripts/FX/NCAfterimageProfile.cs.meta"])),
                        "소유권이 다른 설정 파일 · " + path);
                else Require(Canon(bytes) == Canon(pair.Value), "설치 후 수정된 파일 · " + path);
            }
            return installed;
        }

        static byte[] FormatLike(byte[] template, byte[] current)
        {
            string original = Encoding.UTF8.GetString(current);
            string nl = original.Contains("\r\n") ? "\r\n" : "\n";
            return Encoding.UTF8.GetBytes((original.StartsWith("\uFEFF", StringComparison.Ordinal) ? "\uFEFF" : "") +
                Canon(template).Replace("\n",nl) + (original.EndsWith("\n", StringComparison.Ordinal) ? nl : ""));
        }

        static void Change(bool install)
        {
            var files = ReadPack();
            bool installed = Inspect(files);
            if (install == installed)
            {
                if (installed) Verify();
                else Debug.Log(Prefix + "이미 해제된 상태입니다.");
                return;
            }
            if (install) Prefabs();
            foreach (string p in files.Keys)
            {
                if (p == Original || p.EndsWith(".meta") || !File.Exists(p)) continue;
                var obj = AssetDatabase.LoadMainAssetAtPath(p);
                Require(!obj || !EditorUtility.IsDirty(obj), "편집 중인 파일을 저장하고 다시 실행하세요 · " + p);
            }
            string folder = Backup + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff") + "/";
            Directory.CreateDirectory(folder);
            var before = new Dictionary<string, byte[]>();
            var after = new Dictionary<string, byte[]>();
            string last = Backup + "original-" + Digest(FormatLike(files[FX],File.ReadAllBytes(FX))) + ".bin";
            foreach (var pair in files)
            {
                var p = pair.Key;
                if (p == Original) continue;
                var old = File.Exists(p) ? File.ReadAllBytes(p) : null;
                before.Add(p,old);
                if (old != null) File.WriteAllBytes(folder + Path.GetFileName(p),old);
                byte[] next = install ? pair.Value : null;
                if (p == FX)
                {
                    if (install)
                    {
                        if (!File.Exists(last)) File.WriteAllBytes(last,old);
                        Require(File.ReadAllBytes(last).SequenceEqual(old), "원본 백업 내용 불일치 · " + last);
                        next = FormatLike(pair.Value,old);
                    }
                    else
                    {
                        next = File.Exists(last) ? File.ReadAllBytes(last) : FormatLike(files[Original],old);
                        Require(Canon(next) == Canon(files[Original]), "원본 백업 손상 · " + last);
                    }
                }
                if (install && p == Profile && File.Exists(Backup+"saved.bin"))
                {
                    next = File.ReadAllBytes(Backup+"saved.bin");
                    Require(File.Exists(Backup+"saved.sha") && Digest(next) == File.ReadAllText(Backup+"saved.sha"),
                        "설정 백업 손상 · " + Backup);
                }
                after.Add(p,next);
            }
            File.WriteAllLines(folder + "targets.txt", before.Keys);
            if (!install)
            {
                const string saved = Backup + "saved.bin";
                const string sha = Backup + "saved.sha";
                before[saved] = File.Exists(saved) ? File.ReadAllBytes(saved) : null;
                before[sha] = File.Exists(sha) ? File.ReadAllBytes(sha) : null;
                after[saved] = before[Profile];
                after[sha] = Encoding.UTF8.GetBytes(Digest(before[Profile]));
            }
            SessionState.SetString(Pending, install ? "on" : "off");
            try { Apply(before, after); }
            catch { SessionState.EraseString(Pending); throw; }
            Debug.Log(Prefix + "파일 처리 완료 · 리로드 후 검증 예정 · 백업 " + folder);
            AssetDatabase.Refresh();
        }

        static void Apply(Dictionary<string,byte[]> before, Dictionary<string,byte[]> after)
        {
            var touched = new List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var pair in after)
                {
                    string p = pair.Key;
                    byte[] old = before[p];
                    Require(old == null ? !File.Exists(p) : File.Exists(p) && File.ReadAllBytes(p).SequenceEqual(old),
                        "검사 중 파일 변경 · " + p);
                    touched.Add(p);
                    if (pair.Value == null) File.Delete(p);
                    else File.WriteAllBytes(p,pair.Value);
                }
            }
            catch
            {
                touched.Reverse();
                foreach (var p in touched)
                {
                    try
                    {
                        if (before[p] == null) File.Delete(p);
                        else File.WriteAllBytes(p,before[p]);
                    }
                    catch (Exception ex) { Debug.LogError(Prefix + "롤백 실패 · " + p + " · " + ex.Message); }
                }
                throw;
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        [UnityEditor.Callbacks.DidReloadScripts]
        static void AfterReload()
        {
            if (SessionState.GetString(Pending,"") != "") EditorApplication.delayCall += Finish;
        }
        static void Finish()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Finish; return; }
            var mode = SessionState.GetString(Pending,"");
            SessionState.EraseString(Pending);
            try
            {
                if (mode == "on") Verify();
                if (mode == "off")
                {
                    Require(!Inspect(ReadPack()), "복원 확인 실패 · " + FX);
                    Debug.Log(Prefix + "원본 복원 검증 완료");
                }
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }
}
