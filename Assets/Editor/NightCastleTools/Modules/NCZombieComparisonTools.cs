using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NightCastle.Tooling;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    internal static class NCZombieComparisonTools
    {
        const string Version = "1.0.0"; // preserve 1.0.0 inventory and backup ownership
        const string Prefix = "[Enemy · Zombie Comparison 1.0.3] ";
        const string Pending = "NC.ZombieComparison.1.Reload";
        const string Package = "Assets/Editor/NightCastleTools/Modules/NCZombieComparisonData.bytes";
        const string PackageHash = "7bd3a7dff900d847910ef603df013cc4af4499acb9c64d442f90b76e65aec40b";
        const string BackupRoot = "NCBackups/ZombieComparison";
        const string Vault = BackupRoot + "/" + Version;
        const string Atlas = "NCZombieComparison.bytes";
        static readonly UTF8Encoding Utf = new UTF8Encoding(false, true);
        sealed class Item
        {
            public readonly string path, guid, before, after;
            public string name => Path.GetFileName(path);
            public bool added => before.Length == 0;
            public Item(string p, string g, string b, string a = "")
            { path = p; guid = g; before = b; after = a; }
        }
        static readonly Item[] Files = {
            new Item("Assets/Scripts/StateMachine/BehaviourZombieAttack.cs", "e7dd5ebf6e0df7847b8976f91b5e1290", "50e0ceab21467234fe0273590dc3ab1819c5a1c06d95a7a0007057bfc8fdb847", "25ae9df8ef985c4475ab10c9487d36149c9ac601609a16319b5db70caa3f73bb"),
            new Item("Assets/Scripts/Enemy/EnemyController.cs", "7ea7f47e21515f142a4a0dcbcc2e505b", "8da08dff943b2a6d1383e737ee51db3ce948ff3d49e8905c833ce6d0b1d3c908", "45add19857995b64c36f0b1cd4e825a317cb038e3b47d5d1396f40d60b7c1a37"),
            new Item("Assets/Scripts/Combat/ProjectileController.cs", "6a3de69456717f04fa326ce7880e3ae7", "63b8931f9577d010d7b9264dfae25911d4fdb546f77164f45ca4e834a55b74b7", "efcdcb73d21c80d334e05b0bc947e14e46ad31e4c3b5a43936fa8c6dc9426478"),
            new Item("Assets/Scripts/Combat/SelfBomb.cs", "0dea64473bd3ed8479d89ab491285f12", "24d6e23e688966d731ffaae73436f6f27d7246e31e9ed3a0dddae00b8672cb05", "d1f0b64174dc05a71102a2e7cc06badec1830e038f80ffdb9b5057619924b59f"),
            new Item("Assets/Animations/Enemy/enemy_03/enemy_03_c_attack.anim", "af1ea718740c8ea45b304536bf226ea1", "bf58c5a62f0d120dffb880622814514bd002b8c91d595f5659e9cc7c0e8c0752", "8f3cc610977aeb248f576a89fcccc98f201cfacfb9144a95d9049ce36a6ace86"),
            new Item("Assets/Scripts/Combat/NCZombieShot.cs", "5a3c9813d59e4118b2c59d3fe97afec0", "", "7438ee4a85c6e37b7e9f9f76ff2b8b8638bef3948d9e3c1adb44fcebaa80ca82"),
            new Item("Assets/Scripts/Combat/NCZombieShot.cs.meta", "5a3c9813d59e4118b2c59d3fe97afec0", "", "10b35e79a51097ff37bbca1b232950cd7ea8743abe11908641e0f10a46ef85e1"),
            new Item("Assets/Scripts/Combat/NCZombieCharge.cs", "6edc69e9166f42750c081ddbe20d539a", "", "620eec510cf159b61a278fa23b76cc1c322bf95a8d925285ddd0e9b51a09deca"),
            new Item("Assets/Scripts/Combat/NCZombieCharge.cs.meta", "6edc69e9166f42750c081ddbe20d539a", "", "bb8a13e05c3301ee94267344f0ca1a953756dedb9a43d16c102525ece8f45458"),
            new Item("Assets/Resources/NCZombieComparison.bytes", "57a51ec52ca143f68c658402098a0591", "", "f3bbc6e8901e2e7c3f3439a4ade2ea3a167e8c331f9729910583ec207e540f31"),
            new Item("Assets/Resources/NCZombieComparison.bytes.meta", "57a51ec52ca143f68c658402098a0591", "", "f8ffc63b4928344b13f10571220dc1fa2d265f87aaea7f272b3c82a736768052")
        };
        static readonly Item[] References = {
            new Item("Zombie.prefab", "4dc301b02cecb394a974dd26f2e06d95", "0686d8797fe37b195d7fe58c4690cdd079f80415a38fd133e788b9d8cbd204f6"),
            new Item("Projectile_Acid.prefab", "b52512e206cd0fe4db1708f70ddac30f", "f090a292e02155be3cfaa0248c9f5ab773299a444996705912dcdc79fc58036a"),
            new Item("Projectile_Zombie_Bomb.prefab", "23be79389aa40a646a756e997f694208", "c204feb3d0a1c7cd5422f8cf2480a9d8a52103a3f3e0d87e92977fe0f94c3a34"),
            new Item("fx_acid.anim", "219d0d8668ec1dd4f85eef235845ca6f", "2aa970927c422fe23ff89b9c3870623d50c78ace50f57588de4a2e3f2a7aa07f"),
            new Item("projectile_zombie_bomb.anim", "5870734d96c2f234c9d87362d0c9deb2", "d5f85096542d3384b858e69bedae60d351facf8236a57202750029b4fcd062e9"),
            new Item("Fx_Acid.controller", "f53d868ee9fc5924588433b3e4a1a1b9", "8e773c4d4761194cbddd2115a8d5575a8cc974b82ba9f34d84944b639f7dea83"),
            new Item("Projectile_Zombie_Bomb.controller", "ecdeec0e847ca9349938e396ebb111d5", "41501557729788fa1c66579202e33aaccbb0bc5ea270dc35b4be2095604a531b"),
            new Item("enemy_03.controller", "7983136692454d3439689f34c8bdd595", "f5fbe3d5fff79700fa94954cc29d743ddb313731aec9a8dfb006c491e417ce1e"),
            new Item("enemy_03_a.overrideController", "6ef9baf965a9bec4dba9ef4fd53a000c", "6e35d998600a56154f0dfd806f263c00cd7afa6e436694bb00915ae9cd9adb05"),
            new Item("enemy_03_b.overrideController", "9fc25a40f4a59f244a88c2e6111d7878", "ea3518bbeb2cb1e7d65c0c0faa341f7178ec1bc14a8392215392432ea1e9299d"),
            new Item("enemy_03_c.overrideController", "4708152c3b8351145acd368d5b722642", "8409d9d3d1f08198c07cf9ff6b40bbbaa535aeb4e20d0233855c951dd1fb1740"),
            new Item("enemy_03_a_attack.anim", "16219983536140049a11b76ea6b4173c", "2fe8384d8a4553dcfb7677823abbdae625b462aa2848e15e841f9c591e6cff3c"),
            new Item("enemy_03_attack.anim", "59ddf18503704bd4b902834ac340b221", "aaec6582994d736d8f94b6bed2631cf68930382e84d3b674dc5ee36c234336ca"),
            new Item("enemy_03_b_attack.anim", "6bafdec9ee16c5647b46b7757330d6c4", "af957555c041df9ec7e2c5c8674d7fede704c7b16290f11704ed0a3498c08193"),
            new Item("enemy_03.png", "a8434a01b8979d145a2cc05e4515be9c", "1e6fe9d08bf417c8d7fb26188cd85fc5f782f094e227d7ee079b9733276a3ee8"),
            new Item("enemy_03_a.png", "aa117a46430d17940b40a8cc3e4d6b69", "668437df2c936cad15e488a89b6235c4cf7704843eb082ec49f551524041b8ca"),
            new Item("enemy_03_b.png", "5742a75ccc5f0804eb4ea3ea0f7565b3", "e445b9704face5f60aeaa403a7040c5d2c9aaaed099d280c9901e6f4eb85876e"),
            new Item("enemy_03_c.png", "3514e7750baf9754f8aa64a98fe91ed4", "597dd3f44e17f085ddf202161cd77059863a6549d920554c4ab7f0e0afcf0c6e")
        };

        [NCCommand("enemy.zombie.comparison.check", "Enemy", "좀비 4종 사전 검사",
            NCTab.Routine, NCAction.Check, "첫 비교안의 원본·GUID·LFS 실파일·설치본·백업과 수동 수정 충돌을 확인합니다.", 410)]
        static void Check() => Safe(() => Inspect(false));

        [NCCommand("enemy.zombie.comparison.verify", "Enemy", "좀비 4종 설치 검증",
            NCTab.Routine, NCAction.Check, "스크립트 컴파일 결과와 프레임 시트, C형 클립, 폭발 연결을 검사합니다.", 411)]
        static void Verify() => Safe(() => VerifyState(true));

        [NCCommand("enemy.zombie.comparison.install", "Enemy", "좀비 4종 비교안 설치",
            NCTab.Maintenance, NCAction.Change, "처음에는 4종을 설치하고 기존 설치본에서는 C형 연출만 업데이트합니다.", 410)]
        static void Install() => Safe(() => Apply(true));

        [NCCommand("enemy.zombie.comparison.remove", "Enemy", "좀비 4종 해제 및 원본 복원",
            NCTab.Maintenance, NCAction.Remove, "이 도구가 설치한 신규 파일만 지우고 기존 코드 4개와 C형 클립을 복원합니다.", 411)]
        static void Remove() => Safe(() => Apply(false));

        const string PriorAtlasHash = "02d7df1b336844d48a63510db8af38de27f23036d508f42ca40547744752367e";
        static Item Sheet => Files.Single(x => x.name == Atlas);

        [NCCommand("enemy.zombie.comparison.fire.update", "Enemy", "좀비 C형 연출 업데이트",
            NCTab.Maintenance, NCAction.Change, "설치된 좀비의 시트만 교체합니다. C형 폭발을 원형으로 바꾸고 브레스 열기를 줄입니다.", 408)]
        static void UpdateFire() => Safe(() => SwitchFire(true));

        [NCCommand("enemy.zombie.comparison.fire.restore", "Enemy", "좀비 C형 이전 연출 복원",
            NCTab.Maintenance, NCAction.Remove, "C형의 폭발과 브레스만 1.0.2 연출로 되돌립니다. 4종 설치는 유지합니다.", 409)]
        static void RestoreFire() => Safe(() => SwitchFire(false));

        static void CheckSheet(byte[] bytes, string hash)
        {
            Require(bytes != null && SHA(bytes) == hash, "시트 SHA-256 불일치 · " + Sheet.path);
            var test = Texture(bytes);
            UnityEngine.Object.DestroyImmediate(test);
        }

        static void ImportSheet(string hash)
        {
            var path = Sheet.path;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var imported = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Require(imported && AssetDatabase.GUIDToAssetPath(Sheet.guid) == path, "시트 임포트 오류 · " + path);
            CheckSheet(imported.bytes, hash);
        }

        static void SwitchFire(bool revised)
        {
            var item = Sheet;
            var meta = Files.Single(x => x.path == item.path + ".meta");
            var previous = Read(item.path);
            Require(previous != null, "4종 미설치 · 먼저 좀비 4종 비교안 설치를 실행하세요.");
            Require(AssetDatabase.GUIDToAssetPath(item.guid) == item.path &&
                Hash(meta.path, Read(meta.path)) == meta.after, "시트 GUID 또는 메타 충돌 · " + item.path);
            string from = SHA(previous);
            Require(from == PriorAtlasHash || from == item.after, "수동 변경 또는 다른 버전 · " + item.path);
            string goal = revised ? item.after : PriorAtlasHash;
            if (from == goal)
            {
                ImportSheet(goal);
                Debug.Log(Prefix + (revised ? "C형 수정 연출 적용 상태" : "C형 이전 연출 적용 상태") + " · 변경 없음");
                return;
            }

            Require((File.GetAttributes(item.path) & FileAttributes.ReadOnly) == 0, "읽기 전용 · " + item.path);
            byte[] next = Payload(item);
            if (!revised)
            {
                Require(cache.TryGetValue("previous/" + Atlas, out var prior), "이전 시트 누락 · " + Package);
                next = prior;
            }
            CheckSheet(next, goal);
            EndPreview();

            string folder = BackupRoot + "/CFire-1.0.3/" + from;
            string saved = folder + "/" + Atlas;
            string list = folder + "/inventory.txt";
            string record = "1.0.3\n" + item.path + "|" + item.guid + "|" + from + "|" + goal;
            if (!Directory.Exists(folder))
            {
                string temp = folder + ".tmp-" + Guid.NewGuid().ToString("N");
                Directory.CreateDirectory(temp);
                File.WriteAllBytes(temp + "/" + Atlas, previous);
                File.WriteAllText(temp + "/inventory.txt", record, Utf);
                Directory.Move(temp, folder);
            }
            Require(Same(Read(saved), previous) && File.Exists(list) && File.ReadAllText(list, Utf) == record,
                "C형 시트 백업 충돌 · " + folder);
            Require(Same(Read(item.path), previous), "검사 이후 시트 변경 · " + item.path);
            try
            {
                File.WriteAllBytes(item.path, next);
                Require(Same(Read(item.path), next), "시트 기록 실패 · " + item.path);
                ImportSheet(goal);
            }
            catch (Exception ex)
            {
                try
                {
                    if (!Same(Read(item.path), previous)) File.WriteAllBytes(item.path, previous);
                    ImportSheet(from);
                }
                catch (Exception undo)
                {
                    throw new IOException(ex.Message + "\n원복 실패 · " + undo.Message + "\n백업 · " + saved, ex);
                }
                throw new IOException(ex.Message + "\n기존 시트 복원 완료 · " + item.path, ex);
            }
            Debug.Log(Prefix + (revised ? "C형 연출 업데이트 완료" : "C형 이전 연출 복원 완료") +
                " · " + item.path + "\n백업 · " + saved);
        }

        static void Safe(Action action)
        {
            try
            {
                if (!EditorReady)
                {
                    Debug.LogWarning(Prefix + "편집 모드로 돌아와 컴파일과 임포트가 완료되면 다시 실행하세요.");
                    return;
                }
                action();
            }
            catch (Exception ex) { Debug.LogError(Prefix + ex.Message + "\n" + ex.StackTrace); }
            finally { cache = null; }
        }

        static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }

        static string SHA(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        // No system code page is required. Each supported script has signed-off
        // CP949 and UTF-8 fingerprints for exactly the same source text.
        static readonly Dictionary<string, string> LegacyToUtf8 = new Dictionary<string, string>
        {
            { "e67932615ead015e6b772f09dedf2e135e616deb173c9fda58a0bdde40f65686", "8da08dff943b2a6d1383e737ee51db3ce948ff3d49e8905c833ce6d0b1d3c908" },
            { "72692276a210d915170d9a315fc655aa4eb7a7caf1d1a99109e669d96f5c577e", "45add19857995b64c36f0b1cd4e825a317cb038e3b47d5d1396f40d60b7c1a37" },
            { "216a165b30538fba345f6bd437462e99779e2e3a04a2e20d340bd8823c12a57c", "63b8931f9577d010d7b9264dfae25911d4fdb546f77164f45ca4e834a55b74b7" },
            { "facf66803a75b52aa50ccc877218623fae5c1fdf57e82d92cffbe621a736048e", "efcdcb73d21c80d334e05b0bc947e14e46ad31e4c3b5a43936fa8c6dc9426478" },
            { "5e1b6b9f2443d180024e87286e14a4a9979f43757168b6af05c7703154a343cd", "24d6e23e688966d731ffaae73436f6f27d7246e31e9ed3a0dddae00b8672cb05" },
            { "06141d7a320eeecbb6c851197f4ffc251123f03076eb70a83383fc32c69cfb10", "d1f0b64174dc05a71102a2e7cc06badec1830e038f80ffdb9b5057619924b59f" }
        };
        static bool Bom(byte[] b) => b.Length >= 3 && b[0] == 0xef && b[1] == 0xbb && b[2] == 0xbf;

        static byte[] Normalize(byte[] b, bool trim)
        {
            var dest = new byte[b.Length];
            int count = 0;
            for (int i = Bom(b) ? 3 : 0; i < b.Length; i++)
            {
                if (b[i] == 13 && i + 1 < b.Length && b[i + 1] == 10) continue;
                dest[count++] = b[i];
            }
            if (trim) while (count > 0 && dest[count - 1] == 10) count--;
            Array.Resize(ref dest, count);
            return dest;
        }

        static string Hash(string path, byte[] bytes)
        {
            if (bytes == null) return "";
            if (bytes.Length < 512 && Encoding.ASCII.GetString(bytes).Contains("git-lfs.github.com/spec"))
                throw new IOException("Git LFS 실파일이 필요합니다 · " + path);
            if (path.EndsWith(".bytes") || path.EndsWith(".png")) return SHA(bytes);
            string hash = SHA(Normalize(bytes, true));
            return path.EndsWith(".cs") && !Bom(bytes) && LegacyToUtf8.TryGetValue(hash, out var canonical)
                ? canonical : hash;
        }

        static bool Legacy(Item x, byte[] bytes)
        {
            return bytes != null && x.path.EndsWith(".cs") && !Bom(bytes) &&
                LegacyToUtf8.ContainsKey(SHA(Normalize(bytes, true)));
        }

        static byte[] Read(string file)
        {
            Require(!Directory.Exists(file), "같은 이름의 폴더 · " + file);
            if (!File.Exists(file)) return null;
            Require((File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0, "링크 파일 · " + file);
            return File.ReadAllBytes(file);
        }

        // Only the Editor reads this archive. Do not import any contained script until Install.
        static Dictionary<string, byte[]> cache;
        static byte[] Payload(Item x, bool legacy = false)
        {
            if (cache == null)
            {
                byte[] archive = Read(Package);
                Require(archive != null && SHA(archive) == PackageHash, "설치 데이터 누락 또는 손상 · " + Package);
                var entries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                using (var stream = new MemoryStream(archive, false))
                using (var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read))
                {
                    foreach (var entry in zip.Entries)
                    {
                        using var source = entry.Open();
                        using var buffer = new MemoryStream();
                        source.CopyTo(buffer);
                        entries.Add(entry.FullName, buffer.ToArray());
                    }
                }
                cache = entries;
            }
            string name = (legacy ? "cp949/" : "utf8/") + x.name;
            Require(cache.TryGetValue(name, out var data) && Hash(x.path, data) == x.after,
                "설치 파일 누락 또는 변경 · " + Package + " / " + name);
            return data;
        }

        static void CheckReferences()
        {
            foreach (var r in References)
            {
                string path = AssetDatabase.GUIDToAssetPath(r.guid);
                Require(!string.IsNullOrEmpty(path) && Path.GetFileName(path) == r.path,
                    "참조 GUID 불일치 · " + r.path + " · " + r.guid);
                Require(Hash(path, Read(path)) == r.before, "비교 원본과 다른 에셋 · " + path);
                if (path.EndsWith(".png"))
                {
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                    string stem = Path.GetFileNameWithoutExtension(path);
                    for (int i = 0; i < 6; i++)
                        Require(sprites.Any(s => s.name == stem + "_" + i && Mathf.Approximately(s.pixelsPerUnit, 16f)),
                            "원본 자세 또는 PPU 불일치 · " + path + " / " + i);
                }
            }
        }

        static Dictionary<Item,byte[]> Snapshot() => Files.ToDictionary(x => x, x => Read(x.path));
        static bool State(Dictionary<Item,byte[]> values)
        {
            bool? installed = null;
            var conflicts = new List<string>();
            foreach (var x in Files)
            {
                var hash = Hash(x.path, values[x]);
                bool current = hash == x.after || (x.name == Atlas && hash == PriorAtlasHash);
                if (Legacy(x, values[x])) Debug.Log(Prefix + "CP949 유지 · " + x.path);
                if (!current && hash != x.before)
                {
                    conflicts.Add(x.path + " · 파일 누락, 로컬 변경, 다른 버전 또는 인코딩 · SHA256 " + hash);
                    continue;
                }
                if (installed.HasValue && installed.Value != current)
                    conflicts.Add(x.path + " · 일부만 설치된 상태");
                installed ??= current;
                if (x.path.EndsWith(".meta")) continue;
                string registered = AssetDatabase.GUIDToAssetPath(x.guid);
                if (current || !x.added)
                {
                    if (registered != x.path || !File.Exists(x.path + ".meta") ||
                        !File.ReadAllLines(x.path + ".meta").Contains("guid: " + x.guid))
                        conflicts.Add(x.path + " · .meta GUID 불일치 " + registered);
                }
                else if (!string.IsNullOrEmpty(registered) && registered != x.path && File.Exists(registered))
                    conflicts.Add(x.path + " · GUID 사용 중 " + registered);
            }
            Require(conflicts.Count == 0, "쓰기 중단\n" + string.Join("\n", conflicts));
            return installed == true;
        }

        static string Inventory(Dictionary<Item,byte[]> originals)
        {
            return Version + "\n" + string.Join("\n", Files.Select(x =>
                x.path + "|" + x.guid + "|" + (x.added ? "-" : SHA(originals[x])) + "|" + x.after));
        }

        // Use a separate immutable location for fresh installations. Only the five
        // replaced files determine the key. Unity can rewrite metadata for new files.
        static string NewVault(Dictionary<Item,byte[]> installed)
        {
            var key = string.Join("\n", Files.Where(x => !x.added)
                .Select(x => x.path + "|" + SHA(installed[x])));
            return BackupRoot + "/1.0.2/" + SHA(Utf.GetBytes(key));
        }

        // A 1.0.0/1.0.1 inventory can identify a missing attack script exactly.
        // Use only a byte-for-byte match. No backup file is replaced on disk.
        static byte[] LegacyAttack(Item item, string record)
        {
            if (item.name != "BehaviourZombieAttack.cs") return null;
            var source = Convert.FromBase64String("dXNpbmcgU3lzdGVtLkNvbGxlY3Rpb25zOwp1c2luZyBTeXN0ZW0uQ29sbGVjdGlvbnMuR2VuZXJpYzsKdXNpbmcgVW5pdHlFbmdpbmU7CgpwdWJsaWMgY2xhc3MgQmVoYXZpb3VyWm9tYmllQXR0YWNrIDogU3RhdGVNYWNoaW5lQmVoYXZpb3VyCnsKICAgIFtTZXJpYWxpemVGaWVsZF0gcHJpdmF0ZSBmbG9hdCBkZWxheVRpbWU7CiAgICBwcml2YXRlIEVuZW15Q29tYmF0IGNvbWJhdDsKICAgIHByaXZhdGUgZmxvYXQgdGltZXI7CiAgICBwcml2YXRlIGZsb2F0IGRpcjsKICAgIG92ZXJyaWRlIHB1YmxpYyB2b2lkIE9uU3RhdGVFbnRlcihBbmltYXRvciBhbmltYXRvciwgQW5pbWF0b3JTdGF0ZUluZm8gc3RhdGVJbmZvLCBpbnQgbGF5ZXJJbmRleCkKICAgIHsKICAgICAgICBpZiAoY29tYmF0ID09IG51bGwpCiAgICAgICAgewogICAgICAgICAgICBhbmltYXRvci5UcnlHZXRDb21wb25lbnQob3V0IGNvbWJhdCk7CiAgICAgICAgfQogICAgICAgIHRpbWVyID0gZGVsYXlUaW1lOwogICAgICAgIGRpciA9IGFuaW1hdG9yLnRyYW5zZm9ybS5wYXJlbnQubG9jYWxTY2FsZS54OwogICAgfQoKICAgIG92ZXJyaWRlIHB1YmxpYyB2b2lkIE9uU3RhdGVVcGRhdGUoQW5pbWF0b3IgYW5pbWF0b3IsIEFuaW1hdG9yU3RhdGVJbmZvIHN0YXRlSW5mbywgaW50IGxheWVySW5kZXgpCiAgICB7CiAgICAgICAgaWYodGltZXIgPCAwZikKICAgICAgICB7CiAgICAgICAgICAgIGNvbWJhdC5SYW5nZUF0dGFjaygwLCAwLCBkaXIsIDBmLCAwZik7CiAgICAgICAgICAgIHRpbWVyID0gM2Y7CiAgICAgICAgfQogICAgICAgIGVsc2UKICAgICAgICB7CiAgICAgICAgICAgIHRpbWVyIC09IFRpbWUuZGVsdGFUaW1lOwogICAgICAgIH0KCiAgICB9CiAgICBvdmVycmlkZSBwdWJsaWMgdm9pZCBPblN0YXRlRXhpdChBbmltYXRvciBhbmltYXRvciwgQW5pbWF0b3JTdGF0ZUluZm8gc3RhdGVJbmZvLCBpbnQgbGF5ZXJJbmRleCkKICAgIHsKCiAgICB9CgogICAgLy8gT25TdGF0ZU1vdmUgaXMgY2FsbGVkIHJpZ2h0IGFmdGVyIEFuaW1hdG9yLk9uQW5pbWF0b3JNb3ZlKCkKICAgIC8vb3ZlcnJpZGUgcHVibGljIHZvaWQgT25TdGF0ZU1vdmUoQW5pbWF0b3IgYW5pbWF0b3IsIEFuaW1hdG9yU3RhdGVJbmZvIHN0YXRlSW5mbywgaW50IGxheWVySW5kZXgpCiAgICAvL3sKICAgIC8vICAgIC8vIEltcGxlbWVudCBjb2RlIHRoYXQgcHJvY2Vzc2VzIGFuZCBhZmZlY3RzIHJvb3QgbW90aW9uCiAgICAvL30KCiAgICAvLyBPblN0YXRlSUsgaXMgY2FsbGVkIHJpZ2h0IGFmdGVyIEFuaW1hdG9yLk9uQW5pbWF0b3JJSygpCiAgICAvL292ZXJyaWRlIHB1YmxpYyB2b2lkIE9uU3RhdGVJSyhBbmltYXRvciBhbmltYXRvciwgQW5pbWF0b3JTdGF0ZUluZm8gc3RhdGVJbmZvLCBpbnQgbGF5ZXJJbmRleCkKICAgIC8vewogICAgLy8gICAgLy8gSW1wbGVtZW50IGNvZGUgdGhhdCBzZXRzIHVwIGFuaW1hdGlvbiBJSyAoaW52ZXJzZSBraW5lbWF0aWNzKQogICAgLy99Cn0K");
            foreach (bool windows in new[] { false, true })
            foreach (bool bom in new[] { false, true })
            {
                using var result = new MemoryStream();
                if (bom) result.Write(new byte[] { 0xef, 0xbb, 0xbf }, 0, 3);
                foreach (byte b in source)
                {
                    if (windows && b == 10) result.WriteByte(13);
                    result.WriteByte(b);
                }
                byte[] candidate = result.ToArray();
                string row = item.path + "|" + item.guid + "|" + SHA(candidate) + "|" + item.after;
                if (record.Split('\n').Contains(row)) return candidate;
            }
            return null;
        }

        static Dictionary<Item,byte[]> ReadBackup(string folder, Dictionary<Item,byte[]> original = null)
        {
            string list = folder + "/inventory.txt";
            Require(File.Exists(list), "백업 목록 없음 · " + list);
            string record = File.ReadAllText(list, Utf).Replace("\r\n", "\n").TrimEnd('\n');
            var result = new Dictionary<Item,byte[]>();
            foreach (var x in Files)
            {
                if (x.added) { result.Add(x, null); continue; }
                string file = folder + "/" + x.name;
                byte[] bytes = Read(file);
                if (folder == Vault && bytes == null)
                {
                    bytes = LegacyAttack(x, record);
                    if (bytes != null) Debug.Log(Prefix + "기존 목록의 SHA-256과 일치하는 원본 사용 · " + file);
                }
                Require(bytes != null, "백업 파일이 없습니다 · " + file);
                Require(Hash(file, bytes) == x.before, "백업이 기준 원본과 다릅니다 · " + file);
                if (original != null)
                    Require(Same(bytes, original[x]), "현재 원본과 백업의 인코딩 또는 내용이 다릅니다 · " + x.path);
                result.Add(x, bytes);
            }
            string expected = Inventory(result);
            Require(record == expected || record == expected.Replace(Sheet.after, PriorAtlasHash),
                "백업 목록 또는 해시 오류 · " + list);
            return result;
        }

        static void PlanBackup(Dictionary<Item,byte[]> original, Dictionary<Item,byte[]> installed, bool create)
        {
            // The caller has already verified State(original) and the complete payload.
            string folder = NewVault(installed);
            if (Directory.Exists(folder))
            {
                ReadBackup(folder, original);
                Debug.Log(Prefix + "검증된 기존 백업 유지 · " + folder);
                return;
            }
            Require(!File.Exists(folder), "백업 경로에 같은 이름의 파일이 있습니다 · " + folder);
            if (!create)
            {
                Debug.Log(Prefix + "원본 확인 완료 · 설치할 때 새 백업을 만듭니다 · " + folder);
                return;
            }
            string tmp = folder + ".tmp-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(tmp);
            foreach (var x in Files)
                if (!x.added) File.WriteAllBytes(tmp + "/" + x.name, original[x]);
            File.WriteAllText(tmp + "/inventory.txt", Inventory(original), Utf);
            ReadBackup(tmp, original);
            Directory.Move(tmp, folder);
            ReadBackup(folder, original);
            Debug.Log(Prefix + "원본 백업 완료 · " + folder);
        }

        static Dictionary<Item,byte[]> InstalledBackup(Dictionary<Item,byte[]> installed)
        {
            string folder = NewVault(installed);
            if (!Directory.Exists(folder))
            {
                Require(!File.Exists(folder), "백업 경로 충돌 · " + folder);
                folder = Vault;
            }
            Require(Directory.Exists(folder), "설치된 파일을 확인했으나 원본 백업이 없습니다 · " + BackupRoot);
            var originals = ReadBackup(folder);
            Debug.Log(Prefix + "복원용 백업 확인 · " + folder);
            return originals;
        }

        static bool Inspect(bool verify)
        {
            var snapshot = Snapshot();
            bool installed = State(snapshot);
            CheckReferences();
            if (installed)
            {
                InstalledBackup(snapshot);
                Debug.Log(Prefix + (SHA(snapshot[Sheet]) == PriorAtlasHash ?
                    "C형 이전 연출 · 설치 · 복구에서 좀비 C형 연출 업데이트 가능" : "C형 원형 폭발 적용 상태"));
                if (!verify)
                    foreach (var x in Files) Payload(x, Legacy(x, snapshot[x]));
            }
            else if (!verify)
            {
                var next = Files.ToDictionary(x => x, x => MatchStyle(x, snapshot[x]));
                PlanBackup(snapshot, next, false);
            }
            if (!verify)
            {
                var texture = Texture(Payload(Files.Single(x => x.name == Atlas)));
                UnityEngine.Object.DestroyImmediate(texture);
            }
            Debug.Log(Prefix + (installed ? "설치 상태" : "원본 상태") +
                " · 기준 에셋 " + References.Length + "개 확인\n" +
                string.Join("\n", Files.Select(x => (x.added ? "신규 " : "변경 ") + x.path)));
            return installed;
        }

        static void VerifyState(bool desired)
        {
            Require(Inspect(true) == desired, desired ? "설치되지 않았습니다." : "원본 복원 확인 실패");
            foreach (var x in Files.Where(x => x.path.EndsWith(".cs")))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(x.path);
                if (desired || !x.added)
                    Require(script && script.GetClass() != null, "컴파일 또는 형식 확인 실패 · " + x.path);
                else Require(!script, "스크립트 제거 확인 실패 · " + x.path);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Files.Single(x => x.path.EndsWith(".anim")).path);
            Require(clip && Mathf.Abs(clip.length * 60f - (desired ? 78 : 71)) < .1f, "C형 클립 길이 확인 실패");
            if (desired)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/" + Atlas);
                Require(asset, "임포트 실패 · " + Atlas);
                CheckSheet(asset.bytes, SHA(Read(Sheet.path)));
            }
            Debug.Log(Prefix + (desired ? "설치 검증 완료" : "원본 복원 검증 완료"));
            if (SessionState.GetString(Pending, "") == (desired ? "install" : "remove")) ClearPending();
        }

        static byte[] MatchStyle(Item item, byte[] previous)
        {
            bool legacy = Legacy(item, previous);
            byte[] payload = Payload(item, legacy);
            if (item.added) return payload;
            bool windows = false;
            for (int i = 1; i < previous.Length; i++)
                if (previous[i] == 10) { windows = previous[i - 1] == 13; break; }
            using var output = new MemoryStream();
            if (Bom(previous)) output.Write(previous, 0, 3);
            foreach (byte b in Normalize(payload, false))
            {
                if (windows && b == 10) output.WriteByte(13);
                output.WriteByte(b);
            }
            byte[] result = output.ToArray();
            Require(Hash(item.path, result) == item.after && Legacy(item, result) == legacy,
                "인코딩 또는 쓰기 전 검사 실패 · " + item.path);
            return result;
        }

        static bool Same(byte[] a, byte[] b) => a == null ? b == null : b != null && a.SequenceEqual(b);
        static void Write(string path, byte[] bytes)
        {
            if (bytes == null) File.Delete(path);
            else File.WriteAllBytes(path, bytes);
        }

        static void Apply(bool install)
        {
            var old = Snapshot();
            bool active = State(old);
            if (active && install && SHA(old[Sheet]) == PriorAtlasHash)
            {
                SwitchFire(true);
                return;
            }
            if (active == install)
            {
                Debug.Log(Prefix + (active ? "이미 설치되어 있습니다." : "이미 원본입니다.") + " 변경 없음");
                VerifyState(install);
                return;
            }
            foreach (var x in Files)
            {
                Require(Directory.Exists(Path.GetDirectoryName(x.path)), "상위 경로 누락 · " + x.path);
                if (old[x] != null)
                    Require((File.GetAttributes(x.path) & FileAttributes.ReadOnly) == 0,
                        "읽기 전용 · " + x.path);
            }
            Dictionary<Item,byte[]> next;
            if (install)
            {
                CheckReferences();
                next = Files.ToDictionary(x => x, x => MatchStyle(x, old[x]));
                PlanBackup(old, next, true);
            }
            else
            {
                next = InstalledBackup(old);
            }
            ClearPending();
            EndPreview();
            var touched = new Stack<Item>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var x in Files)
                {
                    Require(Same(Read(x.path), old[x]), "검사 이후 변경됨 · " + x.path);
                    touched.Push(x);
                    Write(x.path, next[x]);
                    Require(Same(Read(x.path), next[x]), "쓰기 검증 실패 · " + x.path);
                }
                SessionState.SetString(Pending, install ? "install" : "remove");
                Debug.Log(Prefix + "기록 완료 · 재컴파일 후 검증합니다.\n" + string.Join("\n", Files.Select(x => x.path)));
            }
            catch (Exception ex)
            {
                ClearPending();
                var failures = new List<string>();
                foreach (var x in touched)
                {
                    try
                    {
                        if (!Same(Read(x.path), old[x])) Write(x.path, old[x]);
                        Require(Same(Read(x.path), old[x]), "원복 내용 불일치");
                    }
                    catch (Exception e) { failures.Add(x.path + " · " + e.Message); }
                }
                throw new IOException(ex.Message + (failures.Count == 0 ? "\n변경 취소 완료" :
                    "\n원복 실패 · " + BackupRoot + "\n" + string.Join("\n", failures)), ex);
            }
            finally { AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh(); }
        }

        // A script reload may be the reload that starts Play Mode. Keep the receipt
        // until the Editor is idle in Edit Mode and a verification actually runs.
        static double readyAfter;
        static bool inPlayTransition;
        static bool EditorReady => !inPlayTransition && !EditorApplication.isPlaying &&
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating;

        [InitializeOnLoadMethod]
        static void ContinueVerification()
        {
            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished -= CompilationFinished;
            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += CompilationFinished;
            EditorApplication.playModeStateChanged -= OnPlayModeChange;
            EditorApplication.playModeStateChanged += OnPlayModeChange;
            ScheduleCheck();
        }

        static void OnPlayModeChange(PlayModeStateChange state)
        {
            inPlayTransition = state != PlayModeStateChange.EnteredEditMode;
            if (inPlayTransition) EditorApplication.update -= AfterReload;
            else ScheduleCheck();
        }

        static void ScheduleCheck()
        {
            EditorApplication.update -= AfterReload;
            if (SessionState.GetString(Pending, "") == "") return;
            readyAfter = EditorApplication.timeSinceStartup + .5;
            EditorApplication.update += AfterReload;
        }

        static void ClearPending()
        {
            EditorApplication.update -= AfterReload;
            SessionState.EraseString(Pending);
        }

        static void CompilationFinished(string assembly, UnityEditor.Compilation.CompilerMessage[] messages)
        {
            if (SessionState.GetString(Pending, "") == "" ||
                !messages.Any(m => m.type == UnityEditor.Compilation.CompilerMessageType.Error)) return;
            ClearPending();
            Debug.LogError(Prefix + "컴파일 오류로 검증 중단 · " + assembly +
                "\nConsole의 오류를 확인하세요. 설치를 취소하려면 Enemy에서 좀비 4종 해제 및 원본 복원을 실행하세요. 백업 · " + BackupRoot);
        }

        static void AfterReload()
        {
            if (!EditorReady)
            {
                readyAfter = EditorApplication.timeSinceStartup + .5;
                return;
            }
            if (EditorApplication.timeSinceStartup < readyAfter) return;
            string request = SessionState.GetString(Pending, "");
            EditorApplication.update -= AfterReload;
            if (request != "install" && request != "remove") return;
            try
            {
                // Never queue an install or removal. Only perform read-only checks.
                VerifyState(request == "install");
            }
            catch (Exception ex)
            {
                if (!EditorReady) { ScheduleCheck(); return; }
                Debug.LogError(Prefix + ex.Message + "\n" + ex.StackTrace);
                ClearPending();
            }
            finally { cache = null; }
        }

        static Texture2D preview;
        static SceneView scene;
        static int cursor, pose;
        static bool paused, slow;
        static double last;
        static readonly string[] Labels = { "기본  산성액", "A  서리", "B  골침", "C  화염" };

        static Texture2D Texture(byte[] png)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!ImageConversion.LoadImage(tex, png, true) || tex.width != 1600 || tex.height != 1620)
            {
                UnityEngine.Object.DestroyImmediate(tex);
                throw new IOException("프레임 시트 형식 오류 · " + Atlas);
            }
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        [NCCommand("enemy.zombie.comparison.preview", "Enemy", "좀비 4종 비교 미리보기",
            NCTab.Test, NCAction.Toggle, "Scene 뷰에서 C형 수정안을 포함한 4종을 미리 봅니다. 재실행하면 닫힙니다.", 410,
            State = nameof(PreviewOpen))]
        static void Preview() => Safe(() =>
        {
            if (preview) { EndPreview(); return; }
            scene = SceneView.lastActiveSceneView;
            Require(scene, "Scene 뷰를 열고 실행하세요.");
            preview = Texture(Payload(Files.Single(x => x.name == Atlas)));
            cursor = 0;
            pose = 0;
            paused = slow = false;
            last = EditorApplication.timeSinceStartup;
            SceneView.duringSceneGui += DrawPreview;
            AssemblyReloadEvents.beforeAssemblyReload += EndPreview;
            EditorApplication.update += Tick;
            scene.Focus();
            scene.Repaint();
        });

        static bool PreviewOpen() => preview != null;
        static void EndPreview()
        {
            EditorApplication.update -= Tick;
            SceneView.duringSceneGui -= DrawPreview;
            AssemblyReloadEvents.beforeAssemblyReload -= EndPreview;
            if (preview) UnityEngine.Object.DestroyImmediate(preview);
            preview = null;
            if (scene) scene.Repaint();
            scene = null;
        }

        static void Tick()
        {
            if (!scene || EditorApplication.isPlayingOrWillChangePlaymode) { EndPreview(); return; }
            double now = EditorApplication.timeSinceStartup;
            if (paused) { last = now; return; }
            int rate = slow ? 30 : 60;
            int ticks = (int)((now - last) * rate);
            if (ticks <= 0) return;
            last += ticks / (double)rate;
            cursor = (cursor + ticks) % 132;
            scene.Repaint();
        }

        static void Tile(int slot, float x, float y, float scale)
        {
            var uv = new Rect((slot % 40) / 40f, 1f - (slot / 40 + 1) / 45f, 1f / 40f, 1f / 45f);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, 40 * scale, 36 * scale), preview, uv, true);
        }

        static void DrawPreview(SceneView view)
        {
            if (scene != view || !preview) return;
            Handles.BeginGUI();
            bool close = false;
            try
            {
                float scale = Mathf.Clamp(Mathf.Floor(Mathf.Min((view.position.width - 130) / 112f,
                    (view.position.height - 140) / 144f)), 1f, 4f);
                float w = Mathf.Max(378f, 116f + 112 * scale);
                float h = 80 + 144 * scale;
                GUI.BeginGroup(new Rect(14, 30, w, h));
                try
                {
                    EditorGUI.DrawRect(new Rect(0,0,w,h), new Color(.055f,.065f,.11f,.99f));
                    GUI.Label(new Rect(10,5,100,22), "F" + cursor.ToString("000"), EditorStyles.whiteBoldLabel);
                    GUI.Label(new Rect(106,5,120,22), "공격   F12 시작", EditorStyles.whiteLabel);
                    GUI.Label(new Rect(106 + 60 * scale,5,125,22), "폭발   F37 시작", EditorStyles.whiteLabel);
                    for (int i = 0; i < 4; i++)
                    {
                        int b = i * 447, a = cursor - 12, d = cursor - 37;
                        int span = i == 3 ? 78 : i == 2 ? 81 : 91;
                        int firing = a - (i == 3 ? 54 : 60);
                        float y = 26 + i * 36 * scale;
                        GUI.Label(new Rect(10,y + 18 * scale - 10,94,22), Labels[i], EditorStyles.whiteLabel);
                        EditorGUI.DrawRect(new Rect(102, y + 29 * scale, w - 112, scale), new Color(.21f,.25f,.34f));
                        int body = a < 0 || a >= span ? 0 : a < 30 ? 2 : 3;
                        Tile(b + 30 + body * 62, 101, y, scale);
                        if (firing >= -17 && firing < 0)
                            Tile(b + 447 + firing, 101 + 8 * scale, y, scale);
                        if (firing >= 0 && firing < 30)
                            Tile(b + firing, 101 + 21 * scale, y, scale);
                        if (d < 90)
                            Tile(b + (d < 62 ? 30 + pose * 62 + Mathf.Max(0,d) : 402 + d - 62),
                                101 + 64 * scale, y, scale);
                    }
                    float by = h - 28;
                    int next = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(10,by - 16,w - 20,14), cursor, 0, 131));
                    if (next != cursor) { cursor = next; paused = true; }
                    if (GUI.Button(new Rect(10,by,62,21), paused ? "재생" : "정지")) paused = !paused;
                    if (GUI.Button(new Rect(76,by,38,21), "−1")) { paused = true; cursor = (cursor + 131) % 132; }
                    if (GUI.Button(new Rect(118,by,38,21), "+1")) { paused = true; cursor = (cursor + 1) % 132; }
                    if (GUI.Button(new Rect(160,by,56,21), slow ? "0.5×" : "1×")) slow = !slow;
                    if (GUI.Button(new Rect(220,by,90,21), "사망 자세 " + pose)) pose = (pose + 1) % 6;
                    close = GUI.Button(new Rect(w - 60,by,50,21), "닫기");
                }
                finally { GUI.EndGroup(); }
            }
            finally { Handles.EndGUI(); }
            if (close) EndPreview();
        }

    }
}
