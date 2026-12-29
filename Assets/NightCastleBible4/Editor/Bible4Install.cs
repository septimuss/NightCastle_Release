using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.Animations;
using UnityEngine;

namespace NightCastle.Bible4.Editor
{
    public static class Bible4Install
    {
        const string Player = "Assets/Resources/Prefabs/Enoch.prefab";
        const string Statue = "Assets/Resources/Prefabs/Obj/Statue.prefab";
        const string Controller = "Assets/Animations/Player/enoch.controller";
        const string Clip = "Assets/Animations/Player/enoch_cast_end.anim";
        const string Sheet = "Assets/Resources/Images/Item/item_bible_extra.png";
        static readonly int[] ids = {31,33,35,36};
        static readonly string[] names = {"shield","grace","spirit","judgment"};
        static readonly string[] icons = {"sanctuary","grace","holy_spirit","judgment"};

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[Bible4] " + message);
        }

        [NCCommand("bible4.install", "Bible", "바이블 4종 설치", NCTab.Maintenance, NCAction.Change,
            "에녹과 석상 프리팹, 애니메이터, 필드 획득 프리팹을 설정합니다.", 10, Legacy = "Tools/Night Castle/Install Bible 4")]
        public static void Install()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Exit Play mode first.");
            Require(Bible4Check.Check(),"Check the imported assets first.");
            var links = AssetDatabase.LoadAssetAtPath<Bible4Links>("Assets/Resources/Bible4Links.asset");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Player);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            var statue = AssetDatabase.LoadAssetAtPath<GameObject>(Statue);
            Require(source && controller && statue,"Restore LFS objects for Enoch, Statue and enoch.controller.");
            var pc = source.GetComponentInChildren<PlayerController>(true);
            Require(pc && pc.GetComponent<BoxCollider2D>(),"Enoch torso not found.");
            Require(source.GetComponentsInChildren<Animator>(true).Any(a=>a.runtimeAnimatorController==controller ||
                (a.runtimeAnimatorController is AnimatorOverrideController o && o.runtimeAnimatorController==controller)),
                "Enoch is using a different controller.");
            bool hasStatueSensor=statue.GetComponentInChildren<EnemySightCheck>(true);
            if (!hasStatueSensor || !statue.GetComponentInChildren<Laser>(true))
                Debug.LogWarning("[Bible4] Inspect Statue prefab. Expected EnemySightCheck and Laser.",statue);
            var sprites=IconSprites();
            Graph(controller);
            EditPrefab(Player,root=>{
                var owner = root.GetComponentInChildren<PlayerController>(true);
                var run = GetOrAdd<BibleRuntime>(owner.gameObject);
                run.torso = owner.GetComponent<BoxCollider2D>();
                run.links = links;
                if (!run.settings) run.settings = links.settings;
                Require(run.settings.Valid,"Check the HolySpiritSettings override on Enoch.");
                if (!run.head) run.head = owner.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t=>t.name=="HeadAnchor" || t.name=="HeadPoint");
                var visual = GetOrAdd<GraceVisual>(owner.gameObject);
                if (visual.parts==null || visual.parts.Length==0)
                    visual.parts = owner.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(r=>GraceVisual.BodyPart(r,owner.transform)).ToArray();
                Require(visual.parts.Length>0,"No Enoch body renderers found.");
                Debug.Log("[Bible4] Grace parts: " + string.Join(", ",visual.parts.Where(r=>r).Select(r=>r.name)));
            });
            if (hasStatueSensor) EditPrefab(Statue,root=>{
                foreach (var sensor in root.GetComponentsInChildren<EnemySightCheck>(true))
                    sensor.statue = true;
            });
            UpdatePickups(sprites);
            AssetDatabase.SaveAssets();
            Debug.Log("[Bible4] Installed 31, 33, 35, 36. Check Enoch, Statue and pickups before scene placement.");
        }
        static T GetOrAdd<T>(GameObject go) where T:Component =>
            go.TryGetComponent(out T component) ? component : go.AddComponent<T>();
        static void EditPrefab(string path,Action<GameObject> apply)
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                apply(root);
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool ok);
                Require(ok,"Save failed: "+path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        const string PickupFolder = "Assets/NightCastleBible4/Pickups";
        const string PickupLayer = "Item";
        const string ShaderName = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        const string MatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static string PickupPath(int i) => PickupFolder+"/Pickup_Bible_"+ids[i]+".prefab";
        static Sprite[] IconSprites()
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToDictionary(s=>s.name);
            Require(icons.All(i=>sprites.ContainsKey("item_bible_"+i)),"Icon slice names do not match: "+Sheet);
            return icons.Select(i=>sprites["item_bible_"+i]).ToArray();
        }
        static Material PickupMaterial()
        {
            if (!AssetDatabase.IsValidFolder(PickupFolder))
                AssetDatabase.CreateFolder("Assets/NightCastleBible4","Pickups");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Require(mat && mat.shader && mat.shader.name==ShaderName && mat.shader.isSupported,
                "Missing or unsupported URP 2D material: "+MatPath);
            return mat;
        }

        // Update the prefab contents in place so scene instance GUIDs and local object IDs survive.
        static void ConfigurePickup(GameObject go,int i,Sprite sprite,Material mat)
        {
            var info=GetOrAdd<ItemInfo>(go);
            info.itemId=ids[i];
            var r=GetOrAdd<SpriteRenderer>(go);
            r.sprite=sprite;
            r.color=Color.white;
            r.sharedMaterial=mat;
            r.sortingLayerName=PickupLayer;
            var body=GetOrAdd<BoxCollider2D>(go);
            body.isTrigger=true;
            if (body.size.x<=0 || body.size.y<=0) body.size=Vector2.one;
            var so=new SerializedObject(info);
            var property=so.FindProperty("itemCollider");
            Require(property!=null,"Missing ItemInfo.itemCollider");
            property.objectReferenceValue=body;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool RendererOK(SpriteRenderer r,Sprite sprite,Material mat)
            => r && r.sprite==sprite && r.sharedMaterial==mat &&
               r.sortingLayerName==PickupLayer && r.color==Color.white;
        static bool PickupOK(GameObject go,int i,Sprite sprite,Material mat)
        {
            if (!go || !go.TryGetComponent(out ItemInfo info) || info.itemId!=ids[i] ||
                !go.TryGetComponent(out BoxCollider2D body) || !body.isTrigger) return false;
            var serializedInfo=new SerializedObject(info);
            var prop=serializedInfo.FindProperty("itemCollider");
            return prop!=null && prop.objectReferenceValue==body &&
                RendererOK(go.GetComponent<SpriteRenderer>(),sprite,mat);
        }

        static Material UpdatePickups(Sprite[] sprites)
        {
            Require(SortingLayer.layers.Any(l=>l.name==PickupLayer),"Missing Item sorting layer.");
            for (int i=0;i<ids.Length;i++)
            {
                var path=PickupPath(i);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) { Require(!System.IO.File.Exists(path),"Unreadable prefab: "+path); continue; }
                var info=prefab.GetComponent<ItemInfo>();
                Require(info && (info.itemId==ids[i] || info.itemId==0),"Unexpected prefab at "+path);
            }
            var mat=PickupMaterial();
            for (int i=0;i<ids.Length;i++)
            {
                var path=PickupPath(i);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var sprite=sprites[i];
                if (prefab)
                {
                    if (PickupOK(prefab,i,sprite,mat)) continue;
                    var old=prefab.GetComponent<SpriteRenderer>();
                    string oldShader=old && old.sharedMaterial && old.sharedMaterial.shader ?
                        old.sharedMaterial.shader.name : "(missing)";
                    Debug.Log($"[Bible4] {ids[i]} prior shader={oldShader}, sorting={old?.sortingLayerName}");
                    int slot=i;
                    EditPrefab(path,root=>ConfigurePickup(root,slot,sprite,mat));
                }
                else
                {
                    var go=new GameObject("Pickup_Bible_"+ids[i]);
                    try
                    {
                        ConfigurePickup(go,i,sprite,mat);
                        go.GetComponent<BoxCollider2D>().size=Vector2.one;
                        PrefabUtility.SaveAsPrefabAsset(go,path,out bool ok);
                        Require(ok,"Save failed: "+path);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(go); }
                }
            }
            for (int i=0;i<ids.Length;i++)
                Require(PickupOK(AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath(i)),i,sprites[i],mat),
                        "Failed to verify "+PickupPath(i));
            Debug.Log("[Bible4] Verified 4 pickups: Item sorting, unlit, white tint, correct sprites and triggers.");
            return mat;
        }

        [NCCommand("bible4.repair", "Bible", "바이블 획득 오브젝트 복구", NCTab.Maintenance, NCAction.Change,
            "획득 프리팹을 저장하고 현재 활성 씬에서 해당 오브젝트를 수정합니다. 씬 저장은 직접 확인하세요.", 20, Legacy = "Tools/Night Castle/Repair Bible 4 Pickups")]
        public static void RepairPickups()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Stop Play mode first.");
            Require(UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage()==null,
                "Exit prefab editing before repairing pickups.");
            var sprites=IconSprites();
            var mat=UpdatePickups(sprites);
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            int found=0, repaired=0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var info in root.GetComponentsInChildren<ItemInfo>(true))
            {
                var go=info.gameObject;
                int i=Array.IndexOf(ids,info.itemId);
                if (i<0) continue;
                string asset=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                bool ours=asset==PickupPath(i);
                bool unpacked=string.IsNullOrEmpty(asset) &&
                    (go.name=="Pickup_Bible_"+ids[i] || go.name.StartsWith("Pickup_Bible_"+ids[i]+" (",StringComparison.Ordinal));
                if (!ours && !unpacked) continue;
                ++found;
                var r=go.GetComponent<SpriteRenderer>();
                if (r && !RendererOK(r,sprites[i],mat))
                {
                    Undo.RecordObject(r,"Repair Bible 4 pickup appearance");
                    r.sprite=sprites[i];
                    r.sharedMaterial=mat;
                    r.sortingLayerName=PickupLayer;
                    r.color=Color.white;
                    if (ours) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    ++repaired;
                }
                if (!PickupOK(go,i,sprites[i],mat))
                    Debug.LogWarning("[Bible4] Check local ItemInfo, collider or renderer override on "+go.name,go);
                int playerLayer=LayerMask.NameToLayer("Player");
                if (playerLayer>=0 && Physics2D.GetIgnoreLayerCollision(go.layer,playerLayer))
                    Debug.LogWarning("[Bible4] Local physics layer ignores Player on "+go.name,go);
            }
            if (repaired>0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Bible4] {scene.name}: {found} matching instances, {repaired} local renderer overrides corrected. Scene was not auto-saved.");
            Bible4RenderProbe.ReportSource();
        }

        static IEnumerable<AnimatorStateMachine> Machines(AnimatorStateMachine root)
        {
            yield return root;
            foreach (var sub in root.stateMachines)
                foreach (var m in Machines(sub.stateMachine)) yield return m;
        }
        static bool HasId(AnimatorState state,int id) =>
            state.behaviours.OfType<BehaviourEnochBible>().Any(b=>b.magicId==id);

        static void Graph(AnimatorController ctrl)
        {
            var machines=ctrl.layers.SelectMany(l=>Machines(l.stateMachine)).Distinct().ToArray();
            var states=machines.SelectMany(m=>m.states).Select(s=>s.state).ToArray();
            var edges=new List<(AnimatorState from, AnimatorStateMachine any, AnimatorStateTransition edge)>();
            foreach (var machine in machines)
            {
                foreach (var e in machine.anyStateTransitions) edges.Add((null,machine,e));
                foreach (var child in machine.states)
                    foreach (var e in child.state.transitions) edges.Add((child.state,null,e));
            }
            var spell=new Dictionary<int,string>{{25,"holyray"},{26,"heal"},{27,"megido"},{28,"barrier"},{30,"enhance"}};
            var template=states.FirstOrDefault(s=>s.transitions.Length>0 &&
                spell.Any(k=>HasId(s,k.Key) && edges.Any(x=>x.edge.destinationState==s &&
                    x.edge.conditions.Any(c=>c.parameter==k.Value))));
            Require(template,"No supported cast transition found.");
            var behaviour=template.behaviours.OfType<BehaviourEnochBible>().First(b=>spell.ContainsKey(b.magicId));
            string key=spell[behaviour.magicId];
            var entrances=edges.Where(x=>x.edge.destinationState==template && x.edge.conditions.Any(c=>c.parameter==key)).ToArray();
            var parent=machines.First(m=>m.states.Any(x=>x.state==template));
            var start=parent.states.First(x=>x.state==template).position;
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Clip);
            if (!clip && template.motion is AnimationClip fallback && fallback.name=="enoch_cast_end") clip=fallback;
            if (!clip) clip=AssetDatabase.FindAssets("enoch_cast_end t:AnimationClip")
                .Select(g=>AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(c=>c && c.name=="enoch_cast_end");
            Require(clip,"Missing enoch_cast_end clip.");
            for (int i=0;i<ids.Length;i++)
            {
                string trigger=names[i];
                var parameter=ctrl.parameters.FirstOrDefault(p=>p.name==trigger);
                Require(parameter==null || parameter.type==AnimatorControllerParameterType.Trigger,"Parameter conflict: "+trigger);
                var matches=states.Where(s=>HasId(s,ids[i])).ToArray();
                Require(matches.Length<=1,"Duplicate cast state "+ids[i]);
                var incoming=edges.Where(x=>x.edge.conditions.Any(c=>c.parameter==trigger)).ToArray();
                if (matches.Length==1)
                {
                    var s=matches[0];
                    Require(parameter!=null && s.motion==clip && s.behaviours.OfType<BehaviourEnochBible>().Count()==1 &&
                        incoming.Length>0 && incoming.All(x=>x.edge.destinationState==s) && s.transitions.Length>0,
                        "Existing state needs review: "+trigger);
                }
                else Require(incoming.Length==0 && !states.Any(s=>s.name=="Bible_"+trigger),"Trigger in use: "+trigger);
            }
            for (int i=0;i<ids.Length;i++)
            {
                if (states.Any(s=>HasId(s,ids[i]))) continue;
                string trigger=names[i];
                if (!ctrl.parameters.Any(p=>p.name==trigger))
                    ctrl.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
                var state=parent.AddState("Bible_"+trigger,start+new Vector3(350,90*(i+1),0));
                state.motion=clip;
                state.speed=template.speed;
                state.writeDefaultValues=template.writeDefaultValues;
                state.tag=template.tag;
                var cast=state.AddStateMachineBehaviour<BehaviourEnochBible>();
                cast.magicId=ids[i];
                cast.fxName=string.IsNullOrEmpty(behaviour.fxName) ? "fx_cast" : behaviour.fxName;
                EditorUtility.SetDirty(cast);
                foreach (var x in entrances)
                {
                    var edge=x.from ? x.from.AddTransition(state) : x.any.AddAnyStateTransition(state);
                    CopyEdge(x.edge,edge,key,trigger,false);
                    if (x.from) x.from.transitions=Prioritize(x.from.transitions,edge,x.edge);
                    else x.any.anyStateTransitions=Prioritize(x.any.anyStateTransitions,edge,x.edge);
                }
                foreach (var old in template.transitions)
                {
                    AnimatorStateTransition next;
                    if (old.isExit) next=state.AddExitTransition();
                    else if (old.destinationStateMachine) next=state.AddTransition(old.destinationStateMachine);
                    else next=state.AddTransition(old.destinationState==template ? state : old.destinationState);
                    CopyEdge(old,next,key,trigger,true);
                }
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(parent);
            EditorUtility.SetDirty(ctrl);
        }
        static AnimatorStateTransition[] Prioritize(AnimatorStateTransition[] all,AnimatorStateTransition edge,AnimatorStateTransition old)
        {
            var list=all.ToList();
            list.Remove(edge);
            list.Insert(list.IndexOf(old)+1,edge);
            return list.ToArray();
        }
        static void CopyEdge(AnimatorStateTransition src,AnimatorStateTransition dst,string key,string next,bool outgoing)
        {
            dst.hasFixedDuration=src.hasFixedDuration;
            dst.duration=src.duration;
            dst.offset=src.offset;
            dst.hasExitTime=src.hasExitTime;
            dst.exitTime=src.exitTime;
            dst.interruptionSource=src.interruptionSource;
            dst.orderedInterruption=src.orderedInterruption;
            dst.canTransitionToSelf=src.canTransitionToSelf;
            if (outgoing && (src.hasExitTime || src.conditions.Length==0))
            {
                dst.hasExitTime=true;
                dst.exitTime=1f;
            }
            foreach (var c in src.conditions)
                dst.AddCondition(c.mode,c.threshold,c.parameter==key ? next : c.parameter);
            EditorUtility.SetDirty(dst);
        }

        [NCCommand("bible4.equip", "Bible", "바이블 4종 테스트 장착", NCTab.Test, NCAction.Play,
            "게임 로드 후 아이템 31, 33, 35, 36을 인벤토리에 추가하고 장착합니다. 테스트 중 저장에 주의하세요.", 10, Legacy = "Tools/Night Castle/Equip Bible 4 (Play Mode)", Mode = NCMode.Play)]
        public static void Equip()
        {
            Require(Application.isPlaying,"Start the game first.");
            var db=DataBase.Instance;
            var parser=Parser.Instance;
            Require(db && parser && db.currentMagic!=null && db.currentMagic.Length==4 &&
                parser.itemDict!=null && ids.All(id=>parser.itemDict.ContainsKey(id)),"Load a game first.");
            for (int i=0;i<ids.Length;i++)
            {
                var item=parser.itemDict[ids[i]];
                db.inventoryItems[ids[i]]=item;
                db.EquipBible(item,i);
            }
        }
    }
}
