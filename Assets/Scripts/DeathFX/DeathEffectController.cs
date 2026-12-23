using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class DeathEffectController : PoolAble
{
    public DeathPixelDatabase database;
    public DeathEffectProfile normal, boss;
    public Material silhouette;
    public ParticleSystem dots;

    // Unity copies sprite geometry on each property access. Keep one copy per live sprite.
    sealed class Geometry
    {
        public readonly Vector2[] local, pixels, uv;
        public readonly Vector3[] scratch;
        public readonly ushort[] indices;
        public Geometry(Sprite sprite)
        {
            local = sprite.vertices;
            pixels = new Vector2[local.Length];
            scratch = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++)
                pixels[i] = local[i] * sprite.pixelsPerUnit + sprite.pivot;
            uv = sprite.uv;
            indices = sprite.triangles;
        }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Sprite, Geometry> geometry = new();

    sealed class Surface
    {
        public MeshRenderer renderer;
        public Mesh mesh;
        public MaterialPropertyBlock block = new();
    }
    struct Sample : IComparable<Sample>
    {
        public Vector3 position;
        public float threshold, size;
        public int CompareTo(Sample other) => threshold.CompareTo(other.threshold);
    }
    readonly List<Surface> surfaces = new();
    readonly List<Sample> samples = new(400);
    DeathCompletion ticket;
    DeathEffectProfile profile;
    int next, count, firstFrame;
    float elapsed;
    bool rendered;

    void Awake()
    {
        TakeSurface().renderer.enabled = false;
    }

    void OnEnable()
    {
        dots.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        rendered = false;
        elapsed = next = count = 0;
        samples.Clear();
    }

    void OnDisable()
    {
        ticket?.Finish("cancelled", true);
        ticket = null;
        foreach (var s in surfaces)
        {
            s.renderer.enabled = false;
            s.block.Clear();
            s.renderer.SetPropertyBlock(null);
        }
        dots.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void OnDestroy()
    {
        foreach (var s in surfaces)
            if (Application.isPlaying) Destroy(s.mesh);
            else DestroyImmediate(s.mesh);
    }

    Surface TakeSurface()
    {
        if (count == surfaces.Count)
        {
            var child = new GameObject("Silhouette");
            child.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Death pose" };
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = child.AddComponent<MeshRenderer>();
            r.sharedMaterial = silhouette;
            child.AddComponent<DeathRenderProbe>().owner = this;
            surfaces.Add(new Surface { renderer = r, mesh = mesh });
        }
        return surfaces[count++];
    }

    public void MarkRendered()
    {
        if (rendered || ticket == null || !Camera.current || Camera.current.cameraType != CameraType.Game) return;
        rendered = true;
        ticket.Log("first camera draw " + Camera.current.name);
    }

    static Matrix4x4 PixelMatrix(DeathVisualSnapshot.Part p) =>
        p.matrix * Matrix4x4.Scale(Vector3.one / p.sprite.pixelsPerUnit) * Matrix4x4.Translate(-p.sprite.pivot);

    public void Play(DeathVisualSnapshot pose, bool isBoss, DeathCompletion completion, DeathEffectProfile custom = null)
    {
        ticket = completion;
        firstFrame = Time.frameCount;
        profile = custom ? custom : isBoss ? boss : normal;
        var group = GetComponent<SortingGroup>();
        group.enabled = pose.grouped;
        group.sortingLayerID = pose.groupLayer;
        group.sortingOrder = pose.groupOrder;
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
        int available = 0;
        foreach (var p in pose.parts)
        {
            var frame = database.Find(p.sprite);
            if (frame != null && frame.pixels.Length != 0)
            {
                var m = PixelMatrix(p);
                float half = .5f * (Mathf.Abs(m.m10) + Mathf.Abs(m.m11));
                foreach (int packed in frame.pixels)
                {
                    float y = m.m10 * ((packed & 65535) + .5f) + m.m11 * ((packed >> 16) + .5f) + m.m13;
                    bottom = Mathf.Min(bottom, y - half);
                    top = Mathf.Max(top, y + half);
                }
                available += frame.pixels.Length;
                continue;
            }
            var bounds = p.sprite.bounds;
            float center = p.matrix.MultiplyPoint3x4(bounds.center).y;
            float radius = Mathf.Abs(p.matrix.m10)*bounds.extents.x + Mathf.Abs(p.matrix.m11)*bounds.extents.y;
            bottom = Mathf.Min(bottom, center - radius);
            top = Mathf.Max(top, center + radius);

        }
        float height = Mathf.Max(.0001f, top - bottom);
        var pr = dots.GetComponent<ParticleSystemRenderer>();
        var main = dots.main;
        main.useUnscaledTime = profile.unscaled;
        main.maxParticles = profile.budget;
        int offset = 0;
        foreach (var p in pose.parts)
        {
            var s = TakeSurface();
            var sprite = p.sprite;
            var r = s.renderer;
            r.gameObject.layer = p.layer;
            r.sortingLayerID = p.sorting;
            r.sortingOrder = p.order;
            if (count == 1 || SortingLayer.GetLayerValueFromID(p.sorting) > SortingLayer.GetLayerValueFromID(pr.sortingLayerID)
                || (p.sorting == pr.sortingLayerID && p.order >= pr.sortingOrder))
            {
                pr.sortingLayerID = p.sorting;
                pr.sortingOrder = p.order + 1;
                dots.gameObject.layer = p.layer;
            }
            var matrix = PixelMatrix(p);
            var h = new Vector4(matrix.m10 / height, matrix.m11 / height, (matrix.m13 - bottom) / height, 0);
            if (!geometry.TryGetValue(sprite, out var g))
            {
                g = new Geometry(sprite);
                geometry.Add(sprite, g);
            }
            var local = transform.worldToLocalMatrix * p.matrix;
            for (int i = 0; i < g.local.Length; i++)
                g.scratch[i] = local.MultiplyPoint3x4(g.local[i]);
            s.mesh.Clear();
            s.mesh.vertices = g.scratch;
            s.mesh.uv = g.uv;
            s.mesh.uv2 = g.pixels;
            s.mesh.SetIndices(g.indices, MeshTopology.Triangles, 0);
            s.block.SetTexture("_MainTex", sprite.texture);
            s.block.SetVector("_Height", h);
            s.block.SetColor("_Tint", p.color);
            s.block.SetColor("_White", profile.white);
            r.enabled = true;

            var frame = database.Find(sprite);
            if (frame == null || available == 0) continue;
            float size = matrix.MultiplyVector(Vector3.right).magnitude;
            int take = Mathf.Min(available, profile.budget);
            for (int j = 0; j < frame.pixels.Length; j++, offset++)
            {
                if ((offset+1)*take/available == offset*take/available) continue;
                int packed = frame.pixels[j], x = packed & 65535, y = (int)((uint)packed >> 16);
                float level = h.x*(x+.5f) + h.y*(y+.5f) + h.z;
                samples.Add(new Sample {
                    position = matrix.MultiplyPoint3x4(new Vector3(x+.5f, y+.5f, 0)),
                    size = size, threshold = Mathf.Clamp01(.72f*level + .28f*DeathPixelDatabase.Noise(x/2,y/2)/255f)
                });
            }
        }
        samples.Sort();
        if (DeathCompletion.Trace) ticket.Log($"leased {GetInstanceID()} parts={count} samples={samples.Count}");
        Draw(0, -1);
        dots.Play();
    }

    void Draw(float flash, float progress)
    {
        for (int i = 0; i < count; i++)
        {
            var s = surfaces[i];
            s.block.SetFloat("_Flash", flash);
            s.block.SetFloat("_Progress", progress);
            s.renderer.SetPropertyBlock(s.block);
        }
        while (next < samples.Count && samples[next].threshold <= progress)
        {
            var a = samples[next++];
            float u = DeathPixelDatabase.Noise(next, next >> 6) / 255f;
            dots.Emit(new ParticleSystem.EmitParams {
                position = a.position, velocity = new Vector3((2*u-1)*profile.drift, (.5f+u)*profile.rise, 0),
                startLifetime = profile.lifetime, startColor = profile.white,
                startSize = a.size*(1 + next % profile.maxPixels), applyShapeToPosition = false
            }, 1);
        }
    }

    void Update()
    {
        if (ticket == null) return;
        if (Time.timeScale == 0)
        {
            if (!dots.isPaused) dots.Pause();
            return;
        }
        if (dots.isPaused) dots.Play();
        if (Time.frameCount == firstFrame) return;
        try { Advance(profile.unscaled ? Time.unscaledDeltaTime : Time.deltaTime); }
        catch (Exception e) { Debug.LogException(e); End("error"); }
    }

    public void Advance(float delta)
    {
        if (ticket == null) return;
        elapsed += delta;
        float p = elapsed < profile.StartDissolve ? -1 : Mathf.Clamp01((elapsed-profile.StartDissolve)/profile.dissolve);
        Draw(Mathf.Clamp01((elapsed-profile.pose)/Mathf.Max(.0001f,profile.flash)), p);
        if (p >= 1 && dots.particleCount == 0) End("complete");
        else if (elapsed > profile.Duration + 1)
        {
            Debug.LogWarning("Death FX timeout");
            End("timeout");
        }
    }

    public void End(string reason)
    {
        if (ticket == null) return;
        ticket.Finish(reason);
        ticket = null;
        if (Pool != null) ReleaseObject();
        else gameObject.SetActive(false);
    }
}
