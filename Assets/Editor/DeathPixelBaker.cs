using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

internal static class DeathPixelBaker
{
    const string Version = "4-alpha128-strata400";
    static readonly HashSet<Sprite> targets = new();
    static readonly HashSet<string> excluded = new();

    static void Add(GameObject root)
    {
        foreach (var enemy in root.GetComponentsInChildren<EnemyController>(true))
        {
            foreach (var model in enemy.sprites)
            {
                if (!model) continue;
                foreach (var r in model.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!DeathVisualSnapshot.Body(r, model.transform))
                    {
                        excluded.Add(r.name);
                        continue;
                    }
                    if (r.sprite) targets.Add(r.sprite);
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                {
                    var controller = animator.runtimeAnimatorController;
                    if (!controller) continue;
                    foreach (var clip in controller.animationClips.Distinct())
                    {
                        if (!clip) continue;
                        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                        {
                            if (b.type != typeof(SpriteRenderer) || b.propertyName != "m_Sprite") continue;
                            var node = b.path == "" ? animator.transform : animator.transform.Find(b.path);
                            if (!node || !node.TryGetComponent<SpriteRenderer>(out var r) ||
                                !DeathVisualSnapshot.Body(r, model.transform)) continue;
                            foreach (var k in AnimationUtility.GetObjectReferenceCurve(clip, b))
                                if (k.value is Sprite sprite) targets.Add(sprite);
                        }
                    }
                }
            }
        }
    }

    internal static void Collect()
    {
        targets.Clear();
        excluded.Clear();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] {"Assets"}))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab) Add(prefab);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] {"Assets/Scenes"}))
        {
            var scene = EditorSceneManager.OpenPreviewScene(AssetDatabase.GUIDToAssetPath(guid));
            try { foreach (var root in scene.GetRootGameObjects()) Add(root); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log($"DeathFX sprites={targets.Count}, excluded={string.Join(",", excluded)}");
        if (targets.Count == 0) throw new Exception("DeathFX no targets");
    }

    static Color32[] Read(Texture2D source)
    {
        var old = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true);
        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0,0,rt.width,rt.height), 0,0,false);
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(copy);
        }
    }

    // Stratify in raster order. Every interval covers the same amount of opaque area.
    static int[] Sample(Sprite sprite, Color32[] data)
    {
        var r = sprite.rect;
        if (sprite.packed || r.xMin < 0 || r.yMin < 0 || r.xMax > sprite.texture.width || r.yMax > sprite.texture.height)
            throw new Exception("Expected unpacked source " + sprite.name);
        int w = sprite.texture.width;
        var opaque = new List<int>();
        for (int y = 0; y < (int)r.height; y++)
            for (int x = 0; x < (int)r.width; x++)
                if (data[((int)r.y+y)*w+(int)r.x+x].a >= 128) opaque.Add(x | (y << 16));
        int count = Math.Min(400, opaque.Count);
        var points = new int[count];
        for (int i = 0; i < count; i++)
        {
            int lo = i*opaque.Count/count, hi = (i+1)*opaque.Count/count;
            points[i] = opaque[lo + DeathPixelDatabase.Noise(i, i/64)*(hi-lo)/256];
        }
        return points;
    }

    internal static void Run(DeathPixelDatabase db, bool rebuild, bool validate)
    {
        Collect();
        var old = db.frames.ToDictionary(f => f.id);
        var keys = new Dictionary<string,string>();
        var frames = new List<DeathPixelDatabase.Frame>();
        int changed = 0, failures = 0;
        foreach (var group in targets.GroupBy(AssetDatabase.GetAssetPath))
        {
            var signature = AssetDatabase.GetAssetDependencyHash(group.Key).ToString();
            Color32[] data = null;
            foreach (var sprite in group)
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long file))
                    throw new Exception("No sprite ID " + sprite.name);
                string id = guid + ":" + file;
                string key = DeathPixelDatabase.Key(sprite);
                string hash = Hash128.Compute(FormattableString.Invariant(
                    $"{Version}/{signature}/{key}/{sprite.pivot.x:R}/{sprite.pivot.y:R}/{sprite.pixelsPerUnit:R}")).ToString();
                if (!keys.TryAdd(key, group.Key))
                {
                    Debug.LogError("DeathFX duplicate " + key + " " + group.Key + " " + keys[key]);
                    failures++;
                    continue;
                }
                bool stale = !old.TryGetValue(id, out var f) || f.hash != hash;
                if (validate || rebuild || stale)
                {
                    data ??= Read(sprite.texture);
                    var pixels = Sample(sprite, data);
                    if (validate && !stale)
                    {
                        var unique = new HashSet<int>();
                        var rect = sprite.rect;
                        foreach (int packed in f.pixels)
                        {
                            int x = packed & 65535, y = packed >> 16;
                            if (x >= rect.width || y < 0 || y >= rect.height || !unique.Add(packed) ||
                                data[((int)rect.y+y)*sprite.texture.width+(int)rect.x+x].a < 128)
                                throw new Exception("Invalid silhouette sample " + key);
                        }
                    }
                    if (stale || !pixels.SequenceEqual(f.pixels))
                    {
                        if (validate) failures++;
                        changed++;
                        f = new DeathPixelDatabase.Frame { id=id, hash=hash, key=key, pixels=pixels };
                    }
                }
                frames.Add(f);
            }
        }
        int empty = frames.Count(f => f.pixels.Length == 0);
        Debug.Log($"DeathFX valid={frames.Count-empty} empty={empty} failed={failures} changed={changed} samples={frames.Sum(f=>f.pixels.Length)}");
        if (failures > 0 || (validate && old.Count != frames.Count)) throw new Exception("DeathFX bake mismatch");
        if (!validate && (changed > 0 || old.Count != frames.Count))
        {
            db.frames = frames.OrderBy(f=>f.id,StringComparer.Ordinal).ToArray();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssetIfDirty(db);
        }
    }
}
