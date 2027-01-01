// Night Castle / Wizard 1.0.2. The installer never references an optional game type.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NightCastle.Tooling;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NightCastle.EditorTools
{
    internal static class NCWizardTools
    {
        const string Module="Enemy", Prefix="[NC Tools / Wizard 1.0.2] ";
        const string PathPack="Assets/Editor/NightCastleTools/Modules/NCWizardPack.bytes";
        const string PackDigest="50764513a61febf89c3beed3b611e2e319060cd4a31a86a56e0d9f01a57bb540", Original="88f00c9506c453fb675f1bbf6db18a324fb701baf371fd4b831db3ba97ed7b20";
        const string Target="Assets/Resources/Prefabs/Enemy/Wizard.prefab", Root="Assets/NCWizard";
        const string Backup="NCBackups/Wizard/1.0.0", Pending="NC.Wizard.102.Verify";
        const string Key="Wizard";
        static readonly string[] Names={"base","a","b","c"};

        [NCCommand("enemy.wizard.check",Module,"Wizard 4종 사전 검사",NCTab.Routine,NCAction.Check,
            "일반 Wizard 원본과 설치 상태, 수동 편집 PNG, GUID 및 발사체 연결을 확인합니다.",430)]
        static void Check() => Run(()=>new Plan().Report());
        [NCCommand("enemy.wizard.verify",Module,"Wizard 4종 설치 검증",NCTab.Routine,NCAction.Check,
            "일반형 6개 슬롯, 전용 컨트롤러, 발사체와 이미지 연결을 확인합니다.",431)]
        static void Verify() => Run(()=>Validate(true));
        [NCCommand("enemy.wizard.preview",Module,"Wizard 4종 시안 보기",NCTab.Test,NCAction.Report,
            "패키지에 포함된 승인 시안 PNG를 기본 이미지 뷰어로 엽니다.",430)]
        static void Preview() => Run(()=>{
            string file = Path.GetFullPath("Library/NCWizard-102-"+PackDigest.Substring(0,10)+".png");
            var image = ReadPack()["preview.png"];
            if (!File.Exists(file)) SaveNew(file,image);
            Need(File.ReadAllBytes(file).SequenceEqual(image),file);
            EditorUtility.OpenWithDefaultApp(file);
        });
        [NCCommand("enemy.wizard.live",Module,"Wizard 실시간 상태 확인",NCTab.Test,NCAction.Report,
            "에녹과의 거리, 최근 순간이동 결과와 실패 원인, 표식 수를 Console에 기록합니다.",431,Mode=NCMode.Play)]
        static void Live()
        {
            int count=0;
            foreach(var a in Resources.FindObjectsOfTypeAll<Animator>())
            {
                if (!a || !a.isActiveAndEnabled || !a.gameObject.scene.IsValid()) continue;
                var w=a.GetComponent("NCWizard");
                if(!w) continue;
                count++;
                var info=w.GetType().GetProperty("Inspection");
                Debug.Log(Prefix+a.transform.position+" "+info?.GetValue(w),w);
            }
            Debug.Log(Prefix+"활성 일반 Wizard "+count+"개");
        }
        [NCCommand("enemy.wizard.install",Module,"Wizard 4종 설치 · 1.0.2 업데이트",NCTab.Maintenance,NCAction.Change,
            "공격 후 대기 시간을 추가합니다. 이전 설치본의 변경된 코드만 갱신합니다.",430,CleanScenes=true)]
        static void Install() => Run(()=>new Plan().Apply(true));
        [NCCommand("enemy.wizard.remove",Module,"Wizard 4종 해제 및 원본 복원",NCTab.Maintenance,NCAction.Remove,
            "수동 편집 PNG를 보관하고 일반 Wizard 원본을 복원한 뒤 설치한 전용 파일만 삭제합니다.",431,CleanScenes=true)]
        static void Remove() => Run(()=>new Plan().Apply(false));

        [NCCommand("enemy.wizard.previous",Module,"Wizard 1.0.1로 전환",NCTab.Maintenance,NCAction.Change,
            "순간이동 수정을 유지하고 공격 후 추가 대기가 없는 1.0.1로 전환합니다.",432,CleanScenes=true)]
        static void Previous() => Run(()=>new Plan().SwitchBack());

        static bool switching;
        static bool Ready => !switching && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isPlaying && !EditorApplication.isUpdating && !EditorApplication.isCompiling;
        static void Run(Action fn)
        {
            try { Need(Ready,"컴파일과 임포트가 끝난 편집 모드에서 실행하세요."); fn(); }
            catch(OperationCanceledException){Debug.Log(Prefix+"취소했습니다.");}
            catch(Exception e){ Debug.LogError(Prefix+e.Message+"\n"+e.StackTrace); }
        }
        static void Need(bool ok,string reason) {if(!ok) throw new InvalidOperationException(reason);}
        static string Digest(byte[] b)
        {
            using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();
        }
        static byte[] Normalize(byte[] b)
        {
            using(var s=new MemoryStream(b.Length))
            {
                for(int i=0;i<b.Length;i++) if(b[i]!=13 || i+1==b.Length || b[i+1]!=10) s.WriteByte(b[i]);
                return s.ToArray();
            }
        }
        static bool Same(byte[] a,byte[] b) => a==null ? b==null : b!=null && a.SequenceEqual(b);
        static byte[] Read(string p) => File.Exists(p)?File.ReadAllBytes(p):null;
        static string Text(byte[] b) => Encoding.UTF8.GetString(b);
        static Dictionary<string,byte[]> ReadPack()
        {
            byte[] raw=File.ReadAllBytes(PathPack);
            Need(Digest(raw)==PackDigest,"배포 파일 해시 불일치 · "+PathPack);
            var result=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            using(var zip=new ZipArchive(new MemoryStream(raw),ZipArchiveMode.Read))
            foreach(var e in zip.Entries)
            {
                using(var m=new MemoryStream())
                using(var stream=e.Open()){stream.CopyTo(m);result.Add(e.FullName,m.ToArray());}
            }
            return result;
        }
        static void SaveNew(string path,byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                file.Write(bytes,0,bytes.Length);
        }
        static void Write(string path,byte[] value)
        {
            if (value==null) File.Delete(path);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path,value);
            }
            Need(Same(Read(path),value),"기록 검증 실패 · "+path);
        }
        static string GuidFrom(byte[] meta)
        {
            var m=Regex.Match(Text(meta),@"(?m)^guid: ([a-f0-9]{32})");
            Need(m.Success,"GUID 누락");return m.Groups[1].Value;
        }
        static void CheckRef(string path,string guid)
        {
            Need(File.Exists(path) && File.Exists(path+".meta") &&
                GuidFrom(Read(path+".meta"))==guid && AssetDatabase.GUIDToAssetPath(guid)==path,
                "파일 또는 GUID 불일치 · "+path);
            var b=Read(path);
            Need(b.Length>0 && !(b.Length<512 && Text(b).Contains("git-lfs.github.com")),"Git LFS 실파일 확인 · "+path);
        }

        sealed class Plan
        {
            const string Controller=Root+"/NCWizard18.controller";
            const string Tuning="NCBackups/Wizard/Settings/NCWizard18.controller";
            internal readonly bool Active, Legacy, First;
            readonly Dictionary<string,byte[]> first=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            readonly Dictionary<string,byte[]> previous=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            readonly Dictionary<string,byte[]> incoming=ReadPack();
            readonly Dictionary<string,byte[]> prior=new Dictionary<string,byte[]>();
            readonly List<string> edited=new List<string>();
            readonly string list;
            readonly byte[] original;
            readonly string backupFile;
            static bool OriginalFile(byte[] bytes)=> bytes!=null && Digest(Normalize(bytes))==Original;

            // Unity serializes the new field on one or all three NCWizardState instances.
            // Only a nonnegative numeric field immediately after a known action is editable.
            static bool ValidTuning(byte[] data,byte[] baseline)
            {
                string clean=Regex.Replace(Text(Normalize(data)),
                    @"(?m)^(  action: [012]\n)  postAttackDelay: (?:\d+(?:\.\d*)?|\.\d+)(?:[Ee][+-]?\d+)?\n","$1");
                return clean==Text(Normalize(baseline));
            }
            string Manifest(Dictionary<string,byte[]> overrides)
            {
                return string.Join("\n",incoming.Keys.OrderBy(k=>k,StringComparer.Ordinal)
                    .Select(k=>Digest(overrides.TryGetValue(k,out var b)?b:incoming[k])+" "+k))+"\n";
            }

            internal Plan()
            {
                CheckRef(Target,"69b9c53cda81e104dba0e59ee3acd61d");
                foreach(var line in Text(incoming["refs.txt"]).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries))
                {
                    var r=line.Split('|');CheckRef(r[0],r[1]);
                    if(Digest(Normalize(Read(r[0])))!=r[2])
                        Debug.LogWarning(Prefix+"공용 참조 변경 감지, 해당 파일은 쓰지 않습니다 · "+r[0]);
                }
                incoming.Remove("refs.txt");incoming.Remove("preview.png");
                foreach(string path in new[]{Root+"/NCWizard.cs",Root+"/NCWizardGround.cs",Root+"/NCWizardState.cs"})
                {
                    first.Add(path,incoming["first/"+path]);
                    incoming.Remove("first/"+path);
                    previous.Add(path,incoming["previous/"+path]);
                    incoming.Remove("previous/"+path);
                }
                bool isFirst=true,isPrevious=true,isCurrent=true;
                byte[] current=Read(Target);
                Active=Same(Normalize(current),Normalize(incoming[Target]));
                Need(Active || OriginalFile(current),"프리팹 버전 또는 로컬 수정 확인 · "+Target);
                Need(Active==Directory.Exists(Root),"전용 폴더 충돌 또는 누락 · "+Root);
                foreach(var kv in incoming)
                {
                    string path=kv.Key;
                    Need((path==Target || path==Root+".meta" || path.StartsWith(Root+"/",StringComparison.Ordinal))
                         && !path.Contains(".."),"경로 오류 · "+path);
                    byte[] local=Read(path);prior.Add(path,local);
                    if (path==Target) continue;
                    if(path.EndsWith(".meta",StringComparison.Ordinal))
                    {
                        string id=GuidFrom(kv.Value), asset=path.Substring(0,path.Length-5);
                        string owner=AssetDatabase.GUIDToAssetPath(id);
                        Need(Active ? owner==asset : string.IsNullOrEmpty(owner),"GUID 충돌 · "+asset+" / "+owner);
                    }
                    if(!Active)
                    {
                        Need(local==null && !Directory.Exists(path),"기존 경로 충돌 · "+path);
                        continue;
                    }
                    Need(local!=null,"설치 파일 누락 · "+path);
                    if(path.EndsWith(".png",StringComparison.Ordinal))
                    {
                        NCManualPng.Validate(path,local,kv.Value);
                        if(!Same(local,kv.Value)) edited.Add(path);
                    }
                    else if(previous.ContainsKey(path))
                    {
                        var actual=Normalize(local);
                        isFirst &= Same(actual,Normalize(first[path]));
                        isPrevious &= Same(actual,Normalize(previous[path]));
                        isCurrent &= Same(actual,Normalize(kv.Value));
                        Need(isFirst || isPrevious || isCurrent,"코드 수정 또는 버전 혼합 · "+path);
                    }
                    else if(path==Controller)
                        Need(ValidTuning(local,kv.Value),"공격 후 대기 시간 이외의 컨트롤러 수정 확인 · "+path);
                    else Need(Same(Normalize(local),Normalize(kv.Value)),"코드, 메타 또는 애니메이션 수정 확인 · "+path);
                }
                First=Active && isFirst;
                Legacy=Active && isPrevious;
                if(Active) foreach(var entry in Directory.EnumerateFileSystemEntries(Root))
                    Need(incoming.ContainsKey(entry.Replace('\\','/')),"전용 폴더에 별도 파일이 있습니다 · "+entry);
                list=Manifest(incoming);
                var legacyList=Manifest(previous);
                var firstList=Manifest(first);
                if(Directory.Exists(Backup))
                foreach(string dir in Directory.GetDirectories(Backup).OrderBy(p=>p,StringComparer.Ordinal))
                {
                    string p=dir+"/Wizard.prefab", log=dir+"/files.txt";
                    var data=Read(p);
                    if(!OriginalFile(data)|| !File.Exists(log) || (!Active && !Same(current,data))) continue;
                    var saved=File.ReadAllText(log);
                    string header=Digest(data)+" "+Target+"\n";
                    if(saved!=header+list && saved!=header+legacyList && saved!=header+firstList) continue;
                    backupFile=p;original=data;break;
                }
                if(Active) Need(original!=null,"검증된 최초 원본 백업이 없습니다 · "+Backup);
                else if(original==null) original=current;
            }
            internal void Report()
            {
                Debug.Log(Prefix+(First?"1.0.0 설치됨 · 업데이트 가능":Legacy?"1.0.1 설치됨 · 업데이트 가능":Active?"1.0.2 설치됨":"미설치 · 설치 가능")+" / 편집 PNG "+edited.Count+"개"+
                    (edited.Count==0?"":"\n"+string.Join("\n",edited)));
            }

            void BackupFirst()
            {
                if(backupFile!=null) { Need(Same(original,Read(backupFile)),"백업이 변경됨 · "+backupFile); return; }
                var dir=Backup+"/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff")+"_"+Guid.NewGuid().ToString("N");
                var log=Encoding.UTF8.GetBytes(Digest(original)+" "+Target+"\n"+list);
                SaveNew(dir+"/Wizard.prefab",original);
                SaveNew(dir+"/files.txt",log);
                Need(Same(original,Read(dir+"/Wizard.prefab")) && Same(log,Read(dir+"/files.txt")),"백업 실패 · "+dir);
                Debug.Log(Prefix+"최초 백업 · "+dir);
            }

            internal void Apply(bool install) => Change(install,false);
            internal void SwitchBack()
            {
                Need(Active,"설치된 일반 Wizard가 없습니다.");
                Change(true,true);
            }
            void Change(bool install,bool wantLegacy)
            {
                bool update=Active && install && (First || Legacy!=wantLegacy);
                if(Active==install && !update){Validate(install);return;}
                Need(UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage()==null,
                     "프리팹 편집 모드를 닫고 실행하세요.");
                var writes=new Dictionary<string,byte[]>();
                if(update)
                {
                    foreach(string path in previous.Keys)
                    {
                        var next=wantLegacy?previous[path]:incoming[path];
                        if(!Same(Normalize(prior[path]),Normalize(next))) writes.Add(path,next);
                    }
                }
                else
                {
                    foreach(var kv in incoming) writes[kv.Key]=install?kv.Value:kv.Key==Target?original:null;
                    if(install)
                    {
                        NCManualPng.Offer(Key,writes,incoming);
                        var settings=Read(Tuning);
                        if(settings!=null && ValidTuning(settings,incoming[Controller]))
                        {
                            writes[Controller]=settings;
                            Debug.Log(Prefix+"마지막 공격 후 대기 설정 복원 · "+Tuning);
                        }
                    }
                }
                foreach(var path in writes.Keys)
                {
                    Need(Same(prior[path],Read(path)),"검사 중 변경됨 · "+path);
                    if(prior[path]!=null)
                        Need((File.GetAttributes(path)&FileAttributes.ReadOnly)==0,"읽기 전용 · "+path);
                }
                if(!install)
                {
                    NCManualPng.Archive(Key,prior,incoming);
                    // Keep user tuning outside the installed folder across removal.
                    var settings=Read(Tuning);
                    Need(settings==null || ValidTuning(settings,incoming[Controller]),"설정 보관본 확인 · "+Tuning);
                    if(!Same(settings,prior[Controller]))
                    {
                        if(settings!=null) SaveNew(Tuning+"."+Guid.NewGuid().ToString("N")+".bak",settings);
                        Write(Tuning,prior[Controller]);
                        Debug.Log(Prefix+"공격 후 대기 설정 보관 · "+Tuning);
                    }
                }
                BackupFirst();
                var order=writes.Keys.OrderBy(k=>k==Target?(install?2:0):1).ThenBy(k=>k,StringComparer.Ordinal).ToArray();
                var history=new Stack<string>();
                AssetDatabase.StartAssetEditing();
                try
                {
                    if(install && !update) Directory.CreateDirectory(Root);
                    foreach(var path in order)
                    {
                        Need(Same(prior[path],Read(path)),"쓰기 직전 변경됨 · "+path);
                        history.Push(path);
                        Write(path,writes[path]);
                    }
                    if(!install) Directory.Delete(Root,false);
                    SessionState.SetString(Pending,wantLegacy?"previous":install?"install":"remove");
                    Debug.Log(Prefix+"파일 적용 완료 · 컴파일 후 자동 검증합니다.");
                }
                catch(Exception ex)
                {
                    SessionState.EraseString(Pending);
                    var issues=new List<string>();
                    while(history.Count>0)
                    {
                        string p=history.Pop();
                        try{Write(p,prior[p]);}catch(Exception e){issues.Add(p+" "+e.Message);}
                    }
                    if(install && !update && Directory.Exists(Root) && !Directory.EnumerateFileSystemEntries(Root).Any())
                        Directory.Delete(Root,false);
                    throw new IOException(ex.Message+(issues.Count==0?" · 작업 전 상태로 복구했습니다.":" · 복원 확인 필요\n"+string.Join("\n",issues)));
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                    AssetDatabase.Refresh();
                    Schedule();
                }
            }
        }

        static void Validate(bool installed,bool? legacy=null)
        {
            var plan=new Plan();
            Need(installed==plan.Active,installed?"설치된 Wizard가 없습니다.":"원본 복원이 필요합니다.");
            if(legacy.HasValue) Need(!plan.First && plan.Legacy==legacy.Value,"요청한 Wizard 버전과 실제 코드가 다릅니다.");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Target);
            Need(prefab,"프리팹 임포트 실패 · "+Target);
            var controller=prefab.GetComponent("EnemyController");
            Need(controller,"EnemyController 연결 누락 · "+Target);
            var slots=new SerializedObject(controller).FindProperty("sprites");
            Need(slots!=null && slots.arraySize==6,"Wizard 성장 슬롯 확인");
            for(int i=0;i<6;i++)
            {
                int skin=Math.Min(i,3);
                string suffix=skin==0?"":"_"+Names[skin];
                var go=slots.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                Need(go && go.name=="Sprite"+suffix,"슬롯 "+i+" 확인");
                var animator=go.GetComponent<Animator>();
                Need(animator && animator.runtimeAnimatorController,"컨트롤러 누락 · "+go.name);
                var w=go.GetComponent("NCWizard");
                if(!installed){ Need(!w,"원본 연결 확인 · "+go.name);continue; }
                Need(w,"컴파일 또는 전용 컴포넌트 누락 · "+go.name);
                string control=Root+"/NCWizard18"+suffix+(skin==0?".controller":".overrideController");
                Need(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)==control,control);
                var data=new SerializedObject(w);
                Need(data.FindProperty("variant").intValue==skin,go.name+" 형 불일치");
                string name=Names[skin];
                foreach(var field in new[]{"bodySheet","spellSheet","warpOut","warpIn"})
                {
                    bool body=field=="bodySheet", spell=field=="spellSheet";
                    string png=Root+"/"+(body?"wizard_"+name:spell?"spell_"+name:"warp_"+name+(field=="warpIn"?"_in":"_out"))+".png";
                    var tex=data.FindProperty(field).objectReferenceValue as Texture2D;
                    Need(tex && AssetDatabase.GetAssetPath(tex)==png && tex.width==(body?96:spell?800:480) &&
                         tex.height==(body?64:spell?1200:144) && tex.filterMode==FilterMode.Point && (!body||tex.isReadable),png);
                    if(body)
                    {
                        var cells=AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>().ToArray();
                        Need(cells.Length==5 && cells.All(s=>s.pixelsPerUnit==16 && s.rect.width==32 &&
                             s.rect.height==32 && Vector2.Distance(s.pivot,new Vector2(12,3))<.01f),png+" 슬라이스 확인");
                        Need(cells.Contains(go.GetComponent<SpriteRenderer>().sprite),png+" 기본 스프라이트 연결 확인");
                        foreach(string pose in new[]{"attack","idle","damaged","cast","dash"})
                        {
                            string clipPath=Root+"/NCWizard18"+suffix+"_"+pose+".anim";
                            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                            Need(clip && Mathf.Approximately(clip.frameRate,60),clipPath);
                            var keys=AnimationUtility.GetObjectReferenceCurveBindings(clip)
                                .SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(clip,b)).ToArray();
                            Need(keys.Length>0 && keys.All(k=>k.value is Sprite sprite && cells.Contains(sprite)),clipPath+" 이미지 키 확인");
                        }
                    }
                }
            }
            var shot=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Projectile/Projectile_BloodMagic.prefab");
            Need(shot && shot.GetComponent("ProjectileController") && shot.GetComponent<CircleCollider2D>() &&
                Mathf.Approximately(shot.GetComponent<CircleCollider2D>().radius,1.4f),"Projectile_BloodMagic 연결 또는 반경 확인");
            plan.Report();
            Debug.Log(Prefix+(installed?"일반 Wizard 4종 연결 검증 완료":"일반 Wizard 원본 복원 확인"));
        }

        static double after;
        [InitializeOnLoadMethod]
        static void Init()
        {
            EditorApplication.playModeStateChanged-=PlayMode;
            EditorApplication.playModeStateChanged+=PlayMode;
            CompilationPipeline.assemblyCompilationFinished-=Compiled;
            CompilationPipeline.assemblyCompilationFinished+=Compiled;
            Schedule();
        }
        static void PlayMode(PlayModeStateChange state)
        {
            switching=state!=PlayModeStateChange.EnteredEditMode;
            if(!switching)Schedule();
        }
        static void Compiled(string path, CompilerMessage[] messages)
        {
            if(SessionState.GetString(Pending,"")=="" || !messages.Any(m=>m.type==CompilerMessageType.Error)) return;
            SessionState.EraseString(Pending);
            Debug.LogError(Prefix+"컴파일 오류로 검증 중지 · "+path+" · 백업 "+Backup);
        }
        static void Schedule()
        {
            EditorApplication.update-=Resume;
            if(SessionState.GetString(Pending,"")=="")return;
            after=EditorApplication.timeSinceStartup+1.5;
            EditorApplication.update+=Resume;
        }
        static void Resume()
        {
            if(!Ready){after=EditorApplication.timeSinceStartup+1;return;}
            if(EditorApplication.timeSinceStartup<after)return;
            EditorApplication.update-=Resume;
            string request=SessionState.GetString(Pending,"");
            SessionState.EraseString(Pending);
            if(request=="install" || request=="remove" || request=="previous")
                Run(()=>Validate(request!="remove",request=="previous"));
        }
    }
}
