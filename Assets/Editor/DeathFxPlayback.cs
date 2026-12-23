using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Batch-only, deliberately never loads the gameplay bootstrap, saves or achievements.
public static class DeathFxPlayback
{
    const string Flag = "NightCastle.DeathFxPlayback";
    const string Output = "Logs/DeathFX/";
    static IEnumerator run;
    static Camera camera;
    static ObjectPoolManager pool;
    static double deadline;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new Exception("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Flag,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag,false)) return;
            SessionState.SetBool(Flag,false);
            deadline=EditorApplication.timeSinceStartup+100;
            run=Check();
            EditorApplication.update+=Step;
        };
    }

    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup>deadline) throw new Exception("Playback timeout");
            if (run.MoveNext()) return;
            Debug.Log("DeathFX playback passed");
            EditorApplication.update-=Step;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.update-=Step;
            EditorApplication.Exit(1);
        }
    }

    static int Capture(string file)
    {
        camera.Render();
        var old=RenderTexture.active;
        RenderTexture.active=camera.targetTexture;
        var image=new Texture2D(512,512,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,512,512),0,0);
        image.Apply();
        RenderTexture.active=old;
        File.WriteAllBytes(Output+file+".png", image.EncodeToPNG());
        var pixels=image.GetPixels32();
        Object.Destroy(image);
        return pixels.Count(p=>p.r>240 && p.g>240 && p.b>240);
    }

    static DeathVisualSnapshot Pose(Sprite sprite, int variation)
    {
        var go=new GameObject("Model");
        var r=go.AddComponent<SpriteRenderer>();
        r.sprite=sprite;
        r.flipX=(variation&1)!=0;
        r.flipY=(variation&2)!=0;
        go.transform.localScale=new Vector3((variation&4)!=0 ? -1:1,1,1);
        go.transform.rotation=Quaternion.Euler(0,0,variation*4);
        var pose=new DeathVisualSnapshot();
        pose.Bind(go);
        pose.Capture();
        go.SetActive(false);
        Object.Destroy(go);
        return pose;
    }

    static DeathEffectController Lease() => pool.GetGo("DeathEffect",Vector2.zero).GetComponent<DeathEffectController>();

    static IEnumerator Check()
    {
        Directory.CreateDirectory(Output);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(DeathFxSetup.Prefab);
        var root=new GameObject("TestPool");
        root.SetActive(false);
        pool=root.AddComponent<ObjectPoolManager>();
        var so=new SerializedObject(pool);
        var list=so.FindProperty("objectInfos");
        list.arraySize=1;
        var entry=list.GetArrayElementAtIndex(0);
        entry.FindPropertyRelative("perfab").objectReferenceValue=prefab;
        entry.FindPropertyRelative("count").intValue=30;
        so.ApplyModifiedPropertiesWithoutUndo();
        root.SetActive(true);
        camera=new GameObject("TestCamera").AddComponent<Camera>();
        camera.gameObject.AddComponent<AudioListener>();
        AudioListener.pause=true;
        camera.targetTexture=new RenderTexture(512,512,24);
        camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.06f,.05f,.11f);
        yield return null;
        DeathCompletion.Trace=true;
        DeathVisualSnapshot normal=null;
        var fixture=new DeathControllerFixture();
        foreach (string name in new[]{"Slime","Saber","Angel","Assassin","Eligos","NightBoss","Lilith"})
        {
            bool boss=name!="Slime";
            var enemy=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/"+(boss?"Boss/":"Enemy/")+name+".prefab").GetComponent<EnemyController>();
            var model=enemy.sprites[0];
            var sprite=model.GetComponent<SpriteRenderer>().sprite;
            var poses=model.GetComponent<Animator>().runtimeAnimatorController.animationClips
                .SelectMany(c=>AnimationUtility.GetObjectReferenceCurveBindings(c)
                    .Where(b=>b.path=="" && b.propertyName=="m_Sprite")
                    .SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(c,b)))
                .Select(k=>k.value as Sprite).Where(s=>s).Distinct().ToArray();
            var pose=Pose(sprite,0);
            if (!boss) normal=pose;
            camera.transform.position=sprite.bounds.center+Vector3.back*10;
            camera.orthographicSize=Mathf.Max(sprite.bounds.extents.x,sprite.bounds.extents.y)*1.35f;
            var original=new GameObject("Reference").AddComponent<SpriteRenderer>();
            original.sprite=sprite;
            original.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(DeathFxSetup.Folder+"Square.mat");
            Capture(name+"-0-source");
            original.enabled=false;
            Object.Destroy(original.gameObject);
            var fx=Lease();
            var ticket=new DeathCompletion();
            fx.Play(pose,boss,ticket);
            var profile=boss?fx.boss:fx.normal;
            Capture(name+"-1-pose");
            if (!File.ReadAllBytes(Output+name+"-0-source.png").SequenceEqual(File.ReadAllBytes(Output+name+"-1-pose.png")))
                throw new Exception("Pose differs from source "+name);
            fx.Advance(profile.StartDissolve-.001f);
            int white=Capture(name+"-2-white");
            for (int step=0;step<20;step++)
            {
                float dt=profile.dissolve/40;
                fx.dots.Simulate(dt,true,false,false);
                fx.Advance(dt+(step==0?.001f:0));
            }
            fx.dots.Simulate(.001f,true,false,false);
            int mid=Capture(name+"-3-mid");
            Debug.Log($"DeathFX {name} white={white} mid={mid} particles={fx.dots.particleCount} poses={poses.Length}");
            if (white==0 || mid==0 || mid>=white || fx.dots.particleCount==0) throw new Exception("Render mismatch "+name);
            fx.dots.Play();
            fx.Advance(profile.dissolve);
            fx.dots.Simulate(profile.lifetime+.05f,true,false,false);
            fx.Advance(.01f);
            if (!ticket.Done || Capture(name+"-4-end")!=0) throw new Exception("Residual "+name);
            var results=new List<DeathCompletion>();
            for (int i=0;i<10;i++)
            {
                results.Add(fixture.Kill(enemy,poses[i*poses.Length/10],i));
            }
            camera.Render();
            if (!boss)
            {
                fixture.Kill(enemy,sprite,0,true);
                var empty = new GameObject("Pool failure");
                empty.SetActive(false);
                ObjectPoolManager.instance=empty.AddComponent<ObjectPoolManager>();
                try { fixture.Kill(enemy,sprite,0,false,true); }
                finally { ObjectPoolManager.instance=pool; Object.Destroy(empty); }
            }
            while (results.Any(t=>!t.Done)) yield return null;
            if (results.Any(t=>t.Cancelled)) throw new Exception("Cancelled "+name);
            Debug.Log("DeathFX "+name+" 10/10 leases finished");
        }
        DeathCompletion.Trace=false;
        var ids=new HashSet<int>();
        for (int pass=0;pass<2;pass++)
        {
            var batch=new DeathEffectController[30];
            var recorder=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC.Alloc",4096,
                Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            var sw=System.Diagnostics.Stopwatch.StartNew();
            for (int i=0;i<30;i++)
            {
                var fx=batch[i]=Lease();
                ids.Add(fx.GetInstanceID());
                fx.Play(normal,false,new DeathCompletion());
            }
            sw.Stop();
            recorder.Stop();
            long gc=recorder.ToArray().Sum(x=>x.Value);
            int records=recorder.Count;
            recorder.Dispose();
            Debug.Log($"DeathFX batch={pass} ms={sw.Elapsed.TotalMilliseconds} allocSamples={records} bytes={gc} unique={ids.Count} db={Profiler.GetRuntimeMemorySizeLong(batch[0].database)}");
            foreach (var fx in batch) fx.Advance(.38f);
            Debug.Log("DeathFX emitted="+batch.Sum(f=>f.dots.particleCount));
            while (batch.Any(f=>f.gameObject.activeSelf)) yield return null;
        }
        if (ids.Count!=30) throw new Exception("Pool grew");
        var paused=new DeathCompletion();
        var pauseFx=Lease();
        pauseFx.Play(normal,true,paused);
        Time.timeScale=0;
        double resume=EditorApplication.timeSinceStartup+3;
        while (EditorApplication.timeSinceStartup<resume) yield return null;
        if (paused.Done) throw new Exception("Pause drift");
        Time.timeScale=.5f;
        while (!paused.Done) yield return null;
        Time.timeScale=1;
        Debug.Log("DeathFX pause/resume passed");
        var missing=new DeathCompletion();
        var testFx=Lease();
        var originalDatabase=testFx.database;
        testFx.database=ScriptableObject.CreateInstance<DeathPixelDatabase>();
        testFx.Play(normal,false,missing);
        testFx.Advance(1);
        if (!missing.Done || testFx.dots.particleCount!=0) throw new Exception("Missing bake fallback");
        Object.Destroy(testFx.database);
        testFx.database=originalDatabase;
        var cancelled=new DeathCompletion();
        var stop=Lease();
        stop.Play(normal,false,cancelled);
        stop.ReleaseObject();
        if (!cancelled.Cancelled || stop.dots.particleCount!=0) throw new Exception("Cancel failed");
        var scene=SceneManager.CreateScene("Death FX unload");
        var disposable=Object.Instantiate(prefab);
        SceneManager.MoveGameObjectToScene(disposable,scene);
        var interrupted=new DeathCompletion();
        disposable.GetComponent<DeathEffectController>().Play(normal,true,interrupted);
        var unload=SceneManager.UnloadSceneAsync(scene);
        while (!unload.isDone) yield return null;
        if (!interrupted.Cancelled) throw new Exception("Unload did not cancel");
        Debug.Log("DeathFX cancellation, pool failure, missing bake and unload passed");
    }
}
