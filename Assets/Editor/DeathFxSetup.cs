using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class DeathFxSetup
{
    const string Menu = "Tools/Night Castle/Death FX/";
    internal const string Folder = "Assets/Resources/DeathFX/";
    const string Pool = "Assets/Resources/Prefabs/System/ObjectPool.prefab";
    const string Start = "Assets/Scenes/Start.unity";
    internal const string Prefab = "Assets/Resources/Prefabs/DeathFX/DeathEffect.prefab";
    static DeathPixelDatabase DB => AssetDatabase.LoadAssetAtPath<DeathPixelDatabase>(Folder+"Pixels.asset");

    [MenuItem(Menu+"Audit")]
    public static void Audit() => DeathPixelBaker.Collect();
    [MenuItem(Menu+"Bake Changed")]
    public static void BakeChanged() => DeathPixelBaker.Run(DB,false,false);
    [MenuItem(Menu+"Rebuild All")]
    public static void RebuildAll() => DeathPixelBaker.Run(DB,true,false);
    [MenuItem(Menu+"Trace")]
    public static void Trace() => DeathCompletion.Trace = !DeathCompletion.Trace;

    static T Ensure<T>(string file, Func<T> make) where T:Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Folder+file);
        if (asset) return asset;
        asset = make();
        AssetDatabase.CreateAsset(asset, Folder+file);
        return asset;
    }

    static Texture2D Noise()
    {
        var t = new Texture2D(64,64,TextureFormat.R8,false,true) {
            filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat };
        byte[] bytes = new byte[4096];
        for (int i=0; i<bytes.Length; i++) bytes[i]=DeathPixelDatabase.Noise(i%64,i/64);
        t.SetPixelData(bytes,0);
        t.Apply(false,false);
        return t;
    }

    static void MakePrefab()
    {
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Resources", "DeathFX");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Prefabs/DeathFX"))
            AssetDatabase.CreateFolder("Assets/Resources/Prefabs", "DeathFX");
        Ensure("Pixels.asset", ScriptableObject.CreateInstance<DeathPixelDatabase>);
        var noise = Ensure("Noise.asset",Noise);
        var mat = Ensure("Silhouette.mat", () => new Material(Shader.Find("NightCastle/DeathSilhouette")));
        if (mat.GetTexture("_Noise") != noise)
        {
            mat.SetTexture("_Noise",noise);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }
        var square = Ensure("Square.mat", () => new Material(Shader.Find("Sprites/Default")));
        var normal = Ensure("Normal.asset", ScriptableObject.CreateInstance<DeathEffectProfile>);
        var boss = Ensure("Boss.asset", () => {
            var p = ScriptableObject.CreateInstance<DeathEffectProfile>();
            p.pose=.15f; p.flash=.45f; p.hold=.25f; p.dissolve=1.2f; p.lifetime=.7f;
            p.budget=320; p.maxPixels=3; p.unscaled=true;
            return p;
        });
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var root = exists ? PrefabUtility.LoadPrefabContents(Prefab) : new GameObject("DeathEffect",typeof(SortingGroup),typeof(DeathEffectController));
        try
        {
            var fx = root.GetComponent<DeathEffectController>();
            if (!exists)
            {
                var child = new GameObject("Pixels");
                child.transform.SetParent(root.transform,false);
                var ps = fx.dots = child.AddComponent<ParticleSystem>();
                ps.Stop();
                var main = ps.main;
                main.playOnAwake=false;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                var shape = ps.shape; shape.enabled=false;
                var emission = ps.emission; emission.enabled=false;
                var fade = ps.colorOverLifetime;
                fade.enabled=true;
                var gradient = new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
                fade.color=gradient;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=square;
            }
            if (exists && fx.database==DB && fx.silhouette==mat && fx.normal && fx.boss) return;
            fx.database=DB; fx.silhouette=mat;
            if (!fx.normal) fx.normal=normal;
            if (!fx.boss) fx.boss=boss;
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
    }

    static bool Register(ObjectPoolManager manager, bool validate)
    {
        var so = new SerializedObject(manager);
        var list = so.FindProperty("objectInfos");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        int found=0;
        for (int i=0;i<list.arraySize;i++)
        {
            var item = list.GetArrayElementAtIndex(i);
            var go = item.FindPropertyRelative("perfab").objectReferenceValue;
            if (go && go.name=="DeathEffect")
            {
                if (go!=prefab || item.FindPropertyRelative("count").intValue<1) throw new Exception("Invalid DeathEffect registration");
                found++;
            }
        }
        if (found==1) return false;
        if (validate || found>1) throw new Exception("DeathEffect registrations="+found);
        int index=list.arraySize++;
        var entry=list.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("perfab").objectReferenceValue=prefab;
        entry.FindPropertyRelative("count").intValue=30;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static void Pools(bool validate)
    {
        var pool = PrefabUtility.LoadPrefabContents(Pool);
        try
        {
            if (Register(pool.GetComponent<ObjectPoolManager>(),validate)) PrefabUtility.SaveAsPrefabAsset(pool,Pool);
        }
        finally { PrefabUtility.UnloadPrefabContents(pool); }
        var scene = SceneManager.GetSceneByPath(Start);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(Start,OpenSceneMode.Additive);
        try
        {
            var manager=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ObjectPoolManager>(true)).Single();
            if (Register(manager,validate) && !EditorSceneManager.SaveScene(scene,Start))
                throw new Exception("Could not save pool in Start");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene,true); }
    }

    [MenuItem(Menu+"Build or Update")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(Start).isDirty)
            throw new Exception("Stop playback and save Start before migration");
        MakePrefab();
        BakeChanged();
        Pools(false);
        Validate();
    }

    [MenuItem(Menu+"Validate")]
    public static void Validate()
    {
        var fx=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<DeathEffectController>();
        if (!fx.normal || !fx.boss || !fx.dots || fx.database!=DB || !fx.silhouette.GetTexture("_Noise") ||
            ShaderUtil.ShaderHasError(fx.silhouette.shader) || fx.dots.main.playOnAwake || fx.dots.emission.enabled ||
            fx.dots.shape.enabled) throw new Exception("Invalid DeathEffect prefab");
        Pools(true);
        DeathPixelBaker.Run(DB,false,true);
        Debug.Log("DeathFX validated");
    }
}
