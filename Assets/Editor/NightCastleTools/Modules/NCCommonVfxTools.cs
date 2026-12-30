// Night Castle Common VFX · Tool Hub 1.0.1 · Unity 6000.3
// Bootstrap only. The game payload need not be installed for this Editor assembly to compile.
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using NightCastle.Tooling;

namespace NightCastle.EditorTools
{
    public sealed class NCCommonVfxTools : EditorWindow
    {
        const string Module="FX · Common";
        const string Label="[NC Common VFX] ";
        const string Package="NightCastle_CommonVFX_1.0.0.zip";
        const string Home="Assets/NightCastle/CommonVFX";
        const string Art=Home+"/Resources/NCCommonVFX/";
        const string Options=Art+"Settings.json";
        const string Pending="NCCommonVFX.pending";
        static readonly UTF8Encoding Utf8=new(false,true);
        static readonly string[] Modes={ "Hit 2 · A → B → C", "Hit 2 · 무작위 (연속 중복 제외)", "Hit 2 · A 고정",
            "Hit 2 · B 고정","Hit 2 · C 고정","Hit 1 · 8프레임" };
        [Serializable] sealed class Settings { public int hitMode; }
        static int ReadMode(byte[] raw)
        {
            string json=Utf8.GetString(raw).TrimStart('\uFEFF');
            var o=JsonUtility.FromJson<Settings>(json);
            if (!json.Contains("\"hitMode\"") || o==null || o.hitMode<0 || o.hitMode>=Modes.Length)
                throw new InvalidDataException("Settings.json의 hitMode는 0~5여야 합니다.");
            return o.hitMode;
        }
        static readonly Dictionary<string,string> Manifest=new(StringComparer.Ordinal)
        {
            { "Assets/NightCastle/CommonVFX/NCCommonArt.cs", "18545b6aeba13f287c9e44fa3340bf4d251725d2ab776a69c604255c8b2fbb24" },
            { "Assets/NightCastle/CommonVFX/NCCommonArt.cs.meta", "4e2b3cebb70a8e6d16415a589e0f391d5c6328808b3ddc17e6dec8bfd0f32f03" },
            { "Assets/NightCastle/CommonVFX/NCCommonBurst.cs", "98c51465634b88570c7fe1ca9a19d81cbc551ba65aa8a724c2d9b9c1df4a5026" },
            { "Assets/NightCastle/CommonVFX/NCCommonBurst.cs.meta", "aef5376c54f1b36045a00411098c074142784a4a9af10fa83103a6c00b0382a1" },
            { "Assets/NightCastle/CommonVFX/NCCommonProbe.cs", "44ec8f64aa9c9524861d4fb404eae00e7e7481a71f880968b5d6e7ad8b59cdf2" },
            { "Assets/NightCastle/CommonVFX/NCCommonProbe.cs.meta", "cdbcf391243765283687339145e119368c49e2fc75405947e78d018debab90bd" },
            { "Assets/NightCastle/CommonVFX/NCGate.cs", "22bcc02845e0b707d649f712aa5973e2387a749b9eefe74fb02c4504b8355bea" },
            { "Assets/NightCastle/CommonVFX/NCGate.cs.meta", "ab9590a05338d5b243269416dce6180bb9d7a23600af416ddd93677303855bb3" },
            { "Assets/NightCastle/CommonVFX/NCGateReveal.cs", "96cad644331d0793579b0897550aa53d7f464b095d0a66201c4715fb47470c32" },
            { "Assets/NightCastle/CommonVFX/NCGateReveal.cs.meta", "3eb40058558481bf7f14c9237a6a4ae0ea13d6e5a88303c4914c1b9c0250d38b" },
            { "Assets/NightCastle/CommonVFX/NCSoulAbsorb.cs", "41b6e0d26818bbd024bbc472b9a230c3b305f9ac3df84c0d15edb7f42472a42c" },
            { "Assets/NightCastle/CommonVFX/NCSoulAbsorb.cs.meta", "6bb3da3b4353299e26c670b381024e1b3becc577cbc6fcbc6eda71762c4cac44" },
            { "Assets/NightCastle/CommonVFX/NCSoulLight.cs", "0e83fe0717c702c4f9324409fbda2fb0dfecf3099bb1976f5989082711d04dfa" },
            { "Assets/NightCastle/CommonVFX/NCSoulLight.cs.meta", "75b8d709d2819366fb8c89938a5d7ee522cfd9eed63574f45db06f1ff0d3ba62" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Absorb.png", "4c24774afa8b44c384d9dfba045f09e8829ffeb3b7bfbb91b15cc194c6504710" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Absorb.png.meta", "48445034b8bb9dee96d4721faa030ab963d644769ff8c5e002f3614b8de89c70" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_A.png", "c709f5410f0f67dd3b84617acb8204e690da23562f589859feec45b8bb506cb5" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_A.png.meta", "832201d2fe9073717f65df54fb98655102a428e4641d4d7f519329a552e06281" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_B.png", "96af016e2ab08c3cd6e36ff97a5b7e100d1903f856af2fe5cc01724bbcf88e0a" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_B.png.meta", "aec9bdacd3892d981a848fafdf71cad2913dc8144ac90a83dd8136bde7ec938d" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_C.png", "8e18f2a450b0f8f2729a27abcf1838b7056925ee43b5d2db0574e3446449d9de" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Fx_Hit_C.png.meta", "ead228992e7f9d3b710923fa0513218bab785c975ea21dd553395b38213b9b88" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Gate.png", "9ab8236b534a52037a89a0182f6e77b111ba9b5375ae32ac31bbad5f4b5f1a9d" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Gate.png.meta", "91cac83f623c489bda6e5f6c7e0562699ddd8ad1b4eabfad94362e63d3dbd6c2" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/GateBack.png", "189dc23c7ca6cae2e2156ef637c6886cea8dd0ec5daaf1e827e3edc7fa3f18ca" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/GateBack.png.meta", "879450f020c16f27f6e0abbccbd349d7822bb914207b870ef27ceb0b07ddf09e" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/GateFront.png", "ef209a3c364a415765cc1d930b6bdd37c30fab2399cc3ee2eb535c47827bcf15" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/GateFront.png.meta", "db7fd58492490fcc4bac5c827dec20089d257c97012d11ca5409e351798ab4c1" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Hit.png", "0ac927c32fc2db72005626ce8b9b3a8f27147305ec6869bbb7cefaeabe726caa" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Hit.png.meta", "28d5939c1ac027b11fd8b497c8cc254f89093119e6c0a9539e710c46e1489a3f" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Pixel.shader", "477b52510253986e5725c08a2bcbd3b137b4e46c859beb2500c8fefa30b26911" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Pixel.shader.meta", "26116e72d0d642925282ee0192bd0b8c9b30693a59ef58bc92a47d0df089f6ec" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/RevealMask.png", "0ae2408d07a52805739ac8148b2c54a90a0051654a59a7464458433a164a7cda" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/RevealMask.png.meta", "fcc13f3f2198692b9fc2a6b33bd266ce832661c11197550b7c2b667a0f93f93f" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Settings.json", "3e8b0ac46ce3e465528915ce4b2e9531f2de9f6db205885fc3df91abb58ff416" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Settings.json.meta", "6a5b7e15229fae2fbd4831d6760fcf81ebeb9cb0e290a3a3b344aeb93019aa37" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Soul.png", "1d55fc60b234b001ae38c4358df0570a88d8d123c087707b55b41dd508f76bd2" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Soul.png.meta", "77d13242f48eefe3de108fd7e1a4a42f8be9d4844791b65744b611f6b490ed72" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Soul10.png", "c71523a277dc469309a4ebbb71099d2d75f21ccc24b3010bc420689a4d0b6e45" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX/Soul10.png.meta", "7e039281109994ad7d2e159e7bdc5f2e5822c57ba4e8502290c71a5ef73654c9" },
            { "Assets/NightCastle/CommonVFX/Resources/NCCommonVFX.meta", "f32a722e9f79767c2ab5da594c3e26b7abfdf424761faf643b6c48d1f6f9c8b6" },
            { "Assets/NightCastle/CommonVFX/Resources.meta", "837e95d84f219d61c31e7d263315378b909f18d3a6bd74cc301f34723c81651d" },
            { "Assets/NightCastle/CommonVFX.meta", "e6457e45995e92a4014fba1638081b25291c31e60218de0a42f73fd2c4bd1506" },
        };

        sealed class Link
        {
            internal readonly string path,before,after;
            internal Link(string p,string a,string b)
            {
                path=p; before=a.Replace("\r\n","\n"); after=b.Replace("\r\n","\n");
            }
        }
        static readonly Link[] Links = {
            new Link(@"Assets/Scripts/FX/FXController.cs", @"        timer = 0f;
        if (lifeTime <= 0f)", @"        timer = 0f;
        if (global::NightCastle.CommonVFX.NCCommonBurst.Begin(this))
        {
            lifeTimeCheck = false;
            return;
        }
        if (lifeTime <= 0f)"),
            new Link(@"Assets/Scripts/Item/SoulInfo.cs", @"        trailCo = StartCoroutine(ReenableTrailNextFixedUpdate());", @"        if (!global::NightCastle.CommonVFX.NCSoulLight.Begin(this, soulValue))
            trailCo = StartCoroutine(ReenableTrailNextFixedUpdate());"),
            new Link(@"Assets/Scripts/Item/SoulInfo.cs", @"        if (!other.CompareTag(""PlayerBody"")) return;", @"        if (!other.CompareTag(""PlayerBody"")) return;
        canPickup = false; // NC Common VFX · one reward per lease"),
            new Link(@"Assets/Scripts/Item/SoulInfo.cs", @"        DataBase.Instance.CalculateSoul(Mathf.Max(1, soulValue));", @"        DataBase.Instance.CalculateSoul(Mathf.Max(1, soulValue));
        try { global::NightCastle.CommonVFX.NCSoulLight.Collected(this); }
        catch (System.Exception ex) { Debug.LogException(ex, this); }"),
            new Link(@"Assets/Scripts/StateMachine/BehaviourEnemyEntry.cs", @"            enemyController.SummonFX();", @"            global::NightCastle.CommonVFX.NCGate.Entry(enemyController, animator, hideEnemy);"),
            new Link(@"Assets/Scripts/StateMachine/BehaviourEnemyEntry.cs", @"        if (!hideEnemy)
        {
            statsManager.IgnoreDamageSwitch(false);", @"        global::NightCastle.CommonVFX.NCGate.EndEntry(animator);
        if (!hideEnemy)
        {
            statsManager.IgnoreDamageSwitch(false);"),
            new Link(@"Assets/Scripts/Manager/EnemySpawnManager.cs", @"                        controller.SummonFX();", @"                        global::NightCastle.CommonVFX.NCGate.Exit(controller);"),
            new Link(@"Assets/Scripts/Enemy/EnemySummoner.cs", @"            if (!string.IsNullOrEmpty(summonEffectName))
            {
                ObjectPoolManager.instance.GetGo(summonEffectName, spawnPos);
            }", @"            global::NightCastle.CommonVFX.NCGate.Ticket ncGate = default;
            if (!string.IsNullOrEmpty(summonEffectName))
            {
                ncGate = global::NightCastle.CommonVFX.NCGate.BeforeSpawn(summonEffectName, spawnPos);
            }"),
            new Link(@"Assets/Scripts/Enemy/EnemySummoner.cs", @"                    Unsubscribe(summonedEnemy);", @"                    ncGate.Bind(enemyController);
                    Unsubscribe(summonedEnemy);"),
            new Link(@"Assets/Scripts/Enemy/EnemySummoner.cs", @"                controller.CleanUp();
            }
            RemoveSummonedEnemy(enemy);", @"                global::NightCastle.CommonVFX.NCGate.Exit(controller);
                controller.CleanUp();
            }
            RemoveSummonedEnemy(enemy);"),
        };

        [NCCommand("commonfx.preflight",Module,"범용 VFX 적용 전 검사",NCTab.Routine,NCAction.Check,
            "현재 5개 스크립트의 연결 지점, 프리팹 4개, 풀 등록과 정렬 레이어를 검사합니다. 파일은 변경하지 않습니다.",10)]
        static void Preflight() => Guard(() => {
            CheckProject();
            PlanSources(true,out bool on);
            Notice("사전 검사 통과\n"+(on?"이미 연결되어 있습니다.":"설치 · 복구에서 ZIP을 임포트할 수 있습니다."));
        });

        [NCCommand("commonfx.import",Module,"범용 VFX ZIP 임포트 · 일괄 적용",NCTab.Maintenance,NCAction.Change,
            "ZIP에서 Hit 1·2, 소환·퇴장, 소울·흡수를 설치합니다. 기존 소스 5개를 백업 후 연결합니다. 원본 프리팹과 풀은 유지합니다.",10)]
        public static void Import()
        {
            string path=EditorUtility.OpenFilePanel("NC Common VFX 패키지 선택","","zip");
            if (!string.IsNullOrEmpty(path)) Guard(()=>ImportFile(path));
        }

        [NCCommand("commonfx.verify",Module,"범용 VFX 설치 검증",NCTab.Routine,NCAction.Check,
            "컴파일된 런타임, 소스 연결, 시트 크기, 필터, 마스크 셰이더와 프리팹을 검사합니다.",20)]
        public static void Validate() => Guard(()=> { ValidateInstalled(); Notice("설치 검증 통과\n"+Modes[ReadMode(File.ReadAllBytes(Options))]); });

        [NCCommand("commonfx.preview",Module,"Hit 패턴 설정 · VFX 미리보기",NCTab.Test,NCAction.Check,
            "시트를 재생하거나 프레임별로 점검합니다. Hit 1과 Hit 2의 순환·무작위·고정 모드를 선택해 저장할 수 있습니다.",10)]
        static void Preview() => Guard(()=> {
            ValidateInstalled();
            var w=GetWindow<NCCommonVfxTools>("Common VFX");
            w.minSize=new Vector2(470,510);
            w.mode=ReadMode(File.ReadAllBytes(Options)); w.epoch=EditorApplication.timeSinceStartup;
            w.Show();
        });

        [NCCommand("commonfx.play",Module,"에녹 주변에서 VFX 재생",NCTab.Test,NCAction.Play,
            "게임 로드 후 Hit 3회, 마법진의 등장·퇴장, 소울 흡수를 시연합니다. 피해나 소울 보상은 발생하지 않습니다.",20,Mode=NCMode.Play)]
        static void Play() => Guard(()=> {
            PlanSources(true,out bool connected);
            if(!connected) throw new InvalidOperationException("범용 VFX를 먼저 설치하세요.");
            var type=typeof(FXController).Assembly.GetType("NightCastle.CommonVFX.NCCommonProbe");
            var start=type?.GetMethod("Run",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public);
            if(start==null) throw new InvalidOperationException("테스트 스크립트를 찾을 수 없습니다.");
            start.Invoke(null,null);
        });

        [NCCommand("commonfx.remove",Module,"범용 VFX 연결 해제",NCTab.Maintenance,NCAction.Remove,
            "설치한 연결 구문만 원복합니다. 추가한 리소스와 도구는 유지하며 원래 Animator와 TrailRenderer로 돌아갑니다.",30)]
        static void Remove() => Guard(()=> {
            var plan=PlanSources(false,out bool on);
            if(!on) { Notice("이미 연결이 해제되어 있습니다."); return; }
            Apply(plan,false);
        });

        static void Notice(string message)
        {
            Debug.Log(Label+message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(Module,message,"확인");
        }

        static void Guard(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) throw;
                EditorUtility.DisplayDialog(Module,"작업을 완료하지 못했습니다.\n"+ex.Message+"\n자세한 내용은 Console을 확인하세요.","확인");
            }
        }

        static string Digest(byte[] bytes)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }

        // Only the exact package entries listed in the compiled manifest can become project files.
        static byte[] ReadEntry(ZipArchiveEntry e)
        {
            if (e.Length<1 || e.Length>2*1024*1024) throw new InvalidDataException(e.FullName);
            using var input=e.Open();
            var data=new byte[(int)e.Length];
            int offset=0;
            while (offset<data.Length)
            {
                int n=input.Read(data,offset,data.Length-offset);
                if(n<=0) throw new EndOfStreamException(e.FullName);
                offset+=n;
            }
            if(input.ReadByte()!=-1) throw new InvalidDataException(e.FullName);
            return data;
        }

        static Dictionary<string,byte[]> ReadZip(Stream input,bool allowBundle)
        {
            using var z=new ZipArchive(input,ZipArchiveMode.Read,true);
            if (allowBundle && z.GetEntry(Package) is ZipArchiveEntry nested)
            {
                using var ms=new MemoryStream(ReadEntry(nested),false);
                return ReadZip(ms,false);
            }
            var data=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            foreach (var entry in z.Entries)
            {
                string path=entry.FullName;
                if (!Manifest.TryGetValue(path,out var expected) || data.ContainsKey(path))
                    throw new InvalidDataException("허용되지 않은 항목 또는 중복 경로 · "+path);
                byte[] bytes=ReadEntry(entry);
                if(Digest(bytes)!=expected) throw new InvalidDataException("패키지 내용 불일치 · "+path);
                data.Add(path,bytes);
            }
            if (data.Count!=Manifest.Count) throw new InvalidDataException("Common VFX ZIP 항목이 빠져 있습니다.");
            return data;
        }

        sealed class Edit
        {
            internal readonly string path;
            internal readonly byte[] from,to;
            internal Edit(string p,byte[] a,byte[] b) { path=p; from=a; to=b; }
        }
        static int Unique(string source,string text)
        {
            int p=source.IndexOf(text,StringComparison.Ordinal);
            if(p<0) return -1;
            return source.IndexOf(text,p+1,StringComparison.Ordinal)<0 ? p : -2;
        }

        static List<Edit> PlanSources(bool install,out bool connected)
        {
            var changes=new List<Edit>();
            int active=0;
            foreach(var group in Links.GroupBy(x=>x.path))
            {
                string path=group.Key;
                byte[] raw=File.ReadAllBytes(path);
                string text=Utf8.GetString(raw);
                bool windows=text.Contains("\r\n");
                string s=text.Replace("\r\n","\n");
                if(s.Contains("\r") || (windows && text!=s.Replace("\n","\r\n")))
                    throw new InvalidDataException("줄바꿈 혼용 · "+path);
                foreach(var link in group)
                {
                    int after=Unique(s,link.after);
                    if(after==-2 || (after<0 && Unique(s,link.before)<0))
                        throw new InvalidOperationException("연결 지점이 다르거나 중복됩니다. 원본 4b79600과 비교하세요.\n"+path+"\n"+link.before);
                    if(after>=0) active++;
                    if (install && after<0) s=s.Replace(link.before,link.after);
                    if (!install && after>=0) s=s.Replace(link.after,link.before);
                }
                if (windows) s=s.Replace("\n","\r\n");
                byte[] updated=Utf8.GetBytes(s);
                if (!raw.SequenceEqual(updated)) changes.Add(new Edit(path,raw,updated));
            }
            if(active!=0 && active!=Links.Length)
                throw new InvalidOperationException("부분 연결 발견 · "+active+"/"+Links.Length+"\n기존 변경 내용을 먼저 확인하세요.");
            connected=active==Links.Length;
            return changes;
        }

        static void CheckProject()
        {
            foreach(var layer in new[]{"Enemy","FX","SummonFX"})
                if (!SortingLayer.layers.Any(l=>l.name==layer)) throw new InvalidOperationException("Sorting Layer 누락 · "+layer);
            const string root="Assets/Resources/Prefabs/";
            var pool=AssetDatabase.LoadAssetAtPath<GameObject>(root+"System/ObjectPool.prefab");
            if(!pool || !pool.TryGetComponent<ObjectPoolManager>(out var mgr)) throw new InvalidOperationException("ObjectPool.prefab 확인 필요");
            var infos=new SerializedObject(mgr);
            var list=infos.FindProperty("objectInfos");
            if(list==null || !list.isArray) throw new InvalidOperationException("objectInfos 배열이 없습니다.");
            foreach(var name in new[]{"Fx/Fx_Hit","Fx/Fx_Summon","Item/SoulItem","Item/SoulItem10"})
            {
                var go=AssetDatabase.LoadAssetAtPath<GameObject>(root+name+".prefab");
                bool soul=name.StartsWith("Item/",StringComparison.Ordinal);
                if(!go || !go.GetComponent<SpriteRenderer>() || !go.GetComponent<Animator>() ||
                    (soul ? !go.GetComponent<SoulInfo>() : !go.GetComponent<FXController>()))
                    throw new InvalidOperationException("프리팹 구조 확인 필요 · "+name);
                int matches=0;
                for(int i=0;i<list.arraySize;i++)
                {
                    var item=list.GetArrayElementAtIndex(i);
                    var prefab=item.FindPropertyRelative("perfab")?.objectReferenceValue as GameObject;
                    if(!prefab || prefab.name!=go.name) continue;
                    if(prefab!=go || item.FindPropertyRelative("count").intValue<1)
                        throw new InvalidOperationException("이름 중복 또는 잘못된 풀 · "+name);
                    matches++;
                }
                if(matches!=1) throw new InvalidOperationException("풀 등록 수 확인 필요 · "+name+" / "+matches);
                if(soul)
                {
                    var so=new SerializedObject(go.GetComponent<SoulInfo>());
                    if (so.FindProperty("soulValue").intValue!=(go.name=="SoulItem10"?10:1))
                        throw new InvalidOperationException("소울 값 확인 필요 · "+name);
                }
            }
        }

        static string GuidOf(byte[] data)
        {
            var line=Utf8.GetString(data).Split('\n').FirstOrDefault(x=>x.StartsWith("guid: ",StringComparison.Ordinal));
            if(line==null || line.Substring(6).Trim().Length!=32) throw new InvalidDataException("잘못된 GUID");
            return line.Substring(6).Trim();
        }

        static bool SamePayload(string path,byte[] a,byte[] b)
        {
            if(path==Options) { ReadMode(a); return true; }
            if(path.EndsWith(".meta",StringComparison.Ordinal)) return GuidOf(a)==GuidOf(b);
            if(path.EndsWith(".png",StringComparison.Ordinal)) return a.SequenceEqual(b);
            return Utf8.GetString(a).Replace("\r\n","\n")==Utf8.GetString(b).Replace("\r\n","\n");
        }

        public static void ImportFile(string path)
        {
            CheckProject();
            using var stream=File.OpenRead(path);
            var files=ReadZip(stream,true);
            var plan=PlanSources(true,out bool connected);
            foreach(var file in files)
            {
                string dest=file.Key;
                if(dest.EndsWith(".meta",StringComparison.Ordinal))
                {
                    string owner=dest.Substring(0,dest.Length-5);
                    string other=AssetDatabase.GUIDToAssetPath(GuidOf(file.Value));
                    if(!string.IsNullOrEmpty(other) && other!=owner) throw new InvalidOperationException("다른 GUID 소유자 · "+other);
                    if(!File.Exists(dest) && (File.Exists(owner) || Directory.Exists(owner)))
                        throw new InvalidOperationException("기존 파일에 메타데이터가 없습니다 · "+owner);
                }
                if(File.Exists(dest))
                {
                    var existing=File.ReadAllBytes(dest);
                    if(dest.StartsWith(Art,StringComparison.Ordinal) && dest.EndsWith(".png",StringComparison.Ordinal)
                       && !existing.SequenceEqual(file.Value))
                    {
                        string meta=dest+".meta";
                        if(!File.Exists(meta) || !files.TryGetValue(meta,out var expectedMeta) ||
                            !SamePayload(meta,File.ReadAllBytes(meta),expectedMeta))
                            throw new InvalidOperationException("PNG의 기존 메타데이터 확인 필요 · "+dest);
                        NCManualPng.Validate(dest,existing,file.Value);
                        ValidateSheet(Sheets.Single(s=>Art+s.name+".png"==dest));
                        Debug.Log(Label+"수동 편집 유지 · "+dest);
                        continue;
                    }
                    if(!SamePayload(dest,existing,file.Value))
                        throw new InvalidOperationException("로컬 변경을 보존하기 위해 중단했습니다.\n"+dest);
                }
                else plan.Add(new Edit(dest,null,file.Value));
            }
            if (plan.Count==0 && connected)
            {
                ValidateInstalled();
                Notice("이미 최신 상태입니다. 변경한 파일이 없습니다."); return;
            }
            Apply(plan,true);
        }

        static void Apply(List<Edit> plan,bool install)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Edit 모드에서 컴파일과 임포트가 끝난 뒤 실행하세요.");
            string backup="Library/NCCommonVFX/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,6);
            Directory.CreateDirectory(backup);
            foreach(var op in plan)
            {
                if(op.from==null)
                {
                    if(File.Exists(op.path) || Directory.Exists(op.path)) throw new IOException("경로 충돌 · "+op.path);
                    continue;
                }
                if(!File.ReadAllBytes(op.path).SequenceEqual(op.from) || (File.GetAttributes(op.path)&FileAttributes.ReadOnly)!=0)
                    throw new IOException("쓰기 전 변경 또는 읽기 전용 · "+op.path);
                string back=backup+"/"+op.path;
                Directory.CreateDirectory(Path.GetDirectoryName(back));
                File.WriteAllBytes(back,op.from);
            }
            File.WriteAllLines(backup+"/changed.txt",plan.Select(x=>(x.from==null?"+ ":"~ ")+x.path));
            var written=new Stack<Edit>();
            var missing=new[]{Home,Home+"/Resources",Home+"/Resources/NCCommonVFX"}.Where(d=>!Directory.Exists(d)).ToArray();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(var e in plan)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(e.path));
                    written.Push(e);
                    File.WriteAllBytes(e.path,e.to);
                    if(!File.ReadAllBytes(e.path).SequenceEqual(e.to)) throw new IOException(e.path);
                }
                PlanSources(install,out bool now);
                if(now!=install) throw new IOException("적용 결과가 일치하지 않습니다.");
                SessionState.SetString(Pending,install?"installed":"removed");
            }
            catch (Exception failure)
            {
                var faults=new List<string>();
                while(written.Count>0)
                {
                    var e=written.Pop();
                    try { if(e.from==null) File.Delete(e.path); else File.WriteAllBytes(e.path,e.from); }
                    catch(Exception ex) { faults.Add(ex.Message); }
                }
                foreach(string d in missing.Reverse())
                    try { if(Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); }
                    catch(Exception ex) { faults.Add(ex.Message); }
                throw new IOException(failure.Message+"\n"+(faults.Count==0?"쓰기 전 상태로 복구했습니다.":"복구 확인 필요 · "+string.Join(" / ",faults))+"\n"+backup,failure);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log(Label+"기록 완료 · "+plan.Count+"개 · 백업 "+Path.GetFullPath(backup));
            AssetDatabase.Refresh();
            EditorApplication.delayCall+=Finish;
        }

        [InitializeOnLoadMethod]
        static void Resume() { if(SessionState.GetString(Pending,"")!="") EditorApplication.delayCall+=Finish; }
        static void Finish()
        {
            string state=SessionState.GetString(Pending,"");
            if(state=="") return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall+=Finish; return; }
            if(state=="installed" && typeof(FXController).Assembly.GetType("NightCastle.CommonVFX.NCCommonBurst")==null) return;
            SessionState.EraseString(Pending);
            Guard(()=>{
                if(state=="installed") { ValidateInstalled(); Notice("설치 검증 통과 · "+Modes[ReadMode(File.ReadAllBytes(Options))]+"\n테스트 탭에서 패턴과 시트를 확인하세요."); }
                else Notice("범용 VFX 연결을 해제했습니다. 기존 프리팹을 사용합니다.");
            });
        }
        sealed class Sheet
        {
            internal readonly string name;
            internal readonly int cell,columns,count,hold;
            internal Sheet(string n,int size,int cols,int length,int ticks)
            {name=n;cell=size;columns=cols;count=length;hold=ticks;}
            internal Texture2D Load()=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+name+".png");
            internal int Duration => name=="Hit" ? 8 : count*hold;
            internal Rect RectAt(int frame)
            {
                int i=name=="Hit" ? Old[frame] : frame/hold;
                int rows=(count+columns-1)/columns;
                return new Rect((i%columns)/(float)columns,1f-(i/columns+1)/(float)rows,1f/columns,1f/rows);
            }
        }
        static readonly int[] Old={0,1,1,2,3,3,4,5};
        static readonly Sheet[] Sheets={
            new("Fx_Hit_A",30,6,12,1), new("Fx_Hit_B",30,6,12,1), new("Fx_Hit_C",30,6,12,1),
            new("Hit",30,6,6,1), new("Gate",31,6,18,2), new("GateBack",31,6,18,2),
            new("GateFront",31,6,18,2), new("RevealMask",31,6,12,1),
            new("Soul",9,4,4,4), new("Soul10",9,4,4,4), new("Absorb",25,6,8,2)
        };
        static readonly string[] SheetNames=Sheets.Select(s=>s.name).ToArray();

        static void ValidateSheet(Sheet s)
        {
            var t=s.Load();
            string path=Art+s.name+".png";
            var i=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!t || !i || t.width!=s.cell*s.columns || t.height!=s.cell*((s.count+s.columns-1)/s.columns)
                || i.mipmapEnabled || i.filterMode!=FilterMode.Point || i.npotScale!=TextureImporterNPOTScale.None
                || i.textureCompression!=TextureImporterCompression.Uncompressed || !i.DoesSourceTextureHaveAlpha())
                throw new InvalidOperationException("시트 크기, 투명도, Point, 압축, NPOT 확인 · "+path);
        }

        public static void ValidateInstalled()
        {
            CheckProject();
            PlanSources(true,out bool installed);
            if(!installed) throw new InvalidOperationException("설치 · 복구 탭에서 ZIP을 먼저 임포트하세요.");
            foreach(var p in Manifest.Keys)
            {
                if(!File.Exists(p)) throw new FileNotFoundException(p);
                if(p.EndsWith(".png",StringComparison.Ordinal) && Digest(File.ReadAllBytes(p))!=Manifest[p])
                    Debug.LogWarning(Label+"배포 후 이미지 변경 · "+p);
            }
            foreach(string n in new[]{"NCCommonArt","NCCommonBurst","NCGate","NCGateReveal","NCSoulLight","NCSoulAbsorb","NCCommonProbe"})
                if(typeof(FXController).Assembly.GetType("NightCastle.CommonVFX."+n)==null)
                    throw new InvalidOperationException("런타임 스크립트 컴파일 확인 · "+n);
            foreach(var s in Sheets) ValidateSheet(s);
            var sh=AssetDatabase.LoadAssetAtPath<Shader>(Art+"Pixel.shader");
            if(!sh || ShaderUtil.ShaderHasError(sh) || (!Application.isBatchMode && !sh.isSupported))
                throw new InvalidOperationException("Pixel.shader의 Console 컴파일 결과 및 URP 설정을 확인하세요.");
            ReadMode(File.ReadAllBytes(Options));
            Debug.Log(Label+"시트 11장 · 프리팹 4개 · 연결 "+Links.Length+"곳 · 런타임 6종과 에디터 재생 테스트 확인");
        }

        int mode,index,frame,speed=1;
        double epoch;
        bool animate=true;
        static readonly string[] Rates={"1×","0.5×","0.25×","0.1×"};
        static readonly float[] Values={1,.5f,.25f,.1f};
        void Update() { if(animate) Repaint(); }
        void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Night Castle   /   Common VFX",EditorStyles.boldLabel);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Options)))
            {
                mode=EditorGUILayout.Popup("게임 피격 효과",mode,Modes);
                if(GUILayout.Button("Hit 설정 저장 · 다음 Play부터 적용"))
                {
                    int chosen=mode;
                    EditorApplication.delayCall+=()=>Guard(()=>SaveMode(chosen));
                }
            }
            EditorGUILayout.Space(8);
            EditorGUI.BeginChangeCheck();
            index=EditorGUILayout.Popup("미리보기 시트",index,SheetNames);
            speed=EditorGUILayout.Popup("재생 속도",speed,Rates);
            if(EditorGUI.EndChangeCheck()) { epoch=EditorApplication.timeSinceStartup; frame=0; }
            var spec=Sheets[index];
            var texture=spec.Load();
            if(!texture) { EditorGUILayout.HelpBox("패키지 설치 후 다시 열어 주세요.",MessageType.Info); return; }
            int n=spec.Duration;
            if(animate)
            {
                int total=n+(index==8 || index==9 ? 0:12);
                frame=(int)((EditorApplication.timeSinceStartup-epoch)*60*Values[speed])%total;
            }
            var rect=GUILayoutUtility.GetRect(100,260,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect,new Color(.085f,.075f,.13f));
            float size=Mathf.Max(1,Mathf.Floor(Mathf.Min(rect.width,rect.height)/spec.cell))*spec.cell;
            var r=new Rect(Mathf.Round(rect.center.x-size*.5f),Mathf.Round(rect.center.y-size*.5f),size,size);
            if(frame>=0 && frame<n) GUI.DrawTextureWithTexCoords(r,texture,spec.RectAt(frame),true);
            EditorGUILayout.LabelField(spec.cell+" × "+spec.cell+" px   /   "+n+" F   /   "+(n/60f).ToString("0.000")+" s");
            bool play=GUILayout.Toggle(animate,"반복 재생");
            if(play!=animate) { animate=play; epoch=EditorApplication.timeSinceStartup; }
            using(new EditorGUI.DisabledScope(animate)) {
                int manual=EditorGUILayout.IntSlider("프레임",Mathf.Clamp(frame,0,n-1),0,n-1);
                if(!animate) frame=manual;
            }
            EditorGUILayout.HelpBox("단일 시트 확인용입니다. 마법진의 몬스터 마스크와 소울 이동 경로는 Play 모드에서 확인하세요.",MessageType.Info);
        }
        static void SaveMode(int selected)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if(ReadMode(File.ReadAllBytes(Options))==selected) return;
            var data=JsonUtility.ToJson(new Settings {hitMode=selected});
            File.WriteAllText(Options,data+"\n",Utf8);
            AssetDatabase.ImportAsset(Options,ImportAssetOptions.ForceSynchronousImport);
            Debug.Log(Label+Modes[selected]+" 저장 완료");
        }
    }
}

