using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Style = NightCastle.Afterimages.NCAfterimageProfile.Style;

namespace NightCastle.Afterimages
{
    // Carries only path state. A turn never changes any earlier sample.
    internal struct TrailPath
    {
        Vector3 previous;
        float remainder;
        bool first;
        public void Reset(Vector3 origin) { previous = origin; remainder = 0; first = true; }
        public int Advance(Vector3 next, float spacing, int limit, Vector3[] points, out Vector3 direction)
        {
            Vector3 start = previous;
            previous = next;
            var delta = next - start;
            delta.z = 0;
            float distance = delta.magnitude;
            direction = Vector3.zero;
            if (distance < .00001f) return 0;
            if (distance > spacing * Mathf.Max(8, limit * 2)) { Reset(next); return 0; }
            direction = delta / distance;
            float offset = first ? 0 : spacing - remainder;
            first = false;
            int n = 0;
            for (; offset <= distance + .00001f; offset += spacing)
            {
                if (n == limit)
                {
                    for (int i = 1; i < limit; ++i) points[i-1] = points[i];
                    --n;
                }
                points[n++] = start + direction * Mathf.Min(offset, distance);
            }
            remainder = Mathf.Clamp(distance + spacing - offset, 0, spacing);
            return n;
        }
    }

    [DefaultExecutionOrder(900)]
    public sealed class NCAfterimageEmitter : MonoBehaviour
    {
        static NCAfterimageProfile config;
        Style style;
        readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> scan = new List<SpriteRenderer>();
        readonly List<Frame> pool = new List<Frame>();
        readonly Dictionary<Sprite, Shape> shapes = new Dictionary<Sprite, Shape>();
        readonly Vector3[] samples = new Vector3[12];
        MaterialPropertyBlock block;
        void Awake() { block = new MaterialPropertyBlock(); }
        SortingGroup group;
        EnemyController enemy;
        PlayerController player;
        GameObject poolRoot;
        TrailPath path;
        bool emitting, previewing;
        int serial;
        int Limit => Mathf.Clamp(style.maxCount, 1, samples.Length);
        float Spacing => Mathf.Max(1f, style.spacingPixels) / Mathf.Max(1f, ReferencePPU());
        bool Dead => (player && player.dead) || (enemy && enemy.DeathResult != null);
        public static bool StartTrail(FXManager owner, ref NCAfterimageEmitter emitter)
        {
            if (!owner.isActiveAndEnabled) return false;
            if (!config) config = Resources.Load<NCAfterimageProfile>("NC_DashAfterimages");
            if (!config) return false;
            if (emitter && emitter.emitting) return true;
            if (emitter && emitter.previewing) emitter.ClearNow();
            var style = config.Resolve(owner.dashFXParticle, owner.transform);
            if (style == null) return false;
            if (!emitter && !owner.TryGetComponent(out emitter))
                emitter = owner.gameObject.AddComponent<NCAfterimageEmitter>();
            return emitter.Begin(style);
        }

        bool Begin(Style selected)
        {
            if (style != selected) ClearNow();
            style = selected;
            enemy = GetComponentInParent<EnemyController>();
            player = GetComponentInParent<PlayerController>();
            group = GetComponentInParent<SortingGroup>();
            sources.Clear();
            GetComponentsInChildren(true, scan);
            foreach (var r in scan)
            {
                bool weapon = r.name.StartsWith("Weapon");
                if (weapon && !style.includeWeapons) continue;
                if (r.transform == transform || r.name.StartsWith("Sprite_") ||
                    r.name.StartsWith("Body") || weapon) sources.Add(r);
            }
            if (sources.Count == 0 || Dead) return false;
            path.Reset(transform.position);
            enabled = true;
            emitting = true;
            return true;
        }

        float ReferencePPU()
        {
            foreach (var r in sources)
                if (r && r.enabled && r.gameObject.activeInHierarchy && r.sprite) return r.sprite.pixelsPerUnit;
            return 16;
        }

        public void StopTrail()
        {
            emitting = false;
            if (Dead) ClearNow();
        }

        void LateUpdate()
        {
            if (style == null || Dead || !config || !config.sharedMaterial) { ClearNow(); return; }
            int live = 0;
            foreach (var frame in pool)
            {
                if (!frame.Live) continue;
                frame.age += Time.deltaTime;
                if (frame.age >= frame.life) frame.Hide();
                else { frame.Paint(block); ++live; }
            }
            if (emitting)
            {
                int n = path.Advance(transform.position, Spacing, Limit, samples, out Vector3 direction);
                for (int i = 0; i < n; ++i) Capture(samples[i], direction, 0);
            }
            else if (live == 0) enabled = false;
        }

        public void ClearNow()
        {
            emitting = false;
            foreach (var frame in pool) frame.Hide();
            if (enabled) enabled = false;
        }
        void OnDisable()
        {
            previewing = false;
            emitting = false;
            foreach (var frame in pool) frame.Hide();
        }
        void OnDestroy()
        {
            foreach (var frame in pool) frame.Dispose();
            if (poolRoot) Destroy(poolRoot);
        }

        Frame Take()
        {
            if (!poolRoot)
            {
                foreach (var f in pool) f.Dispose();
                pool.Clear();
                poolRoot = new GameObject("NC Afterimages (pool)");
                if (gameObject.scene.IsValid() && gameObject.scene.isLoaded && poolRoot.scene != gameObject.scene)
                    SceneManager.MoveGameObjectToScene(poolRoot, gameObject.scene);
            }
            Frame oldest = null;
            int active = 0;
            Frame spare = null;
            foreach (var f in pool)
            {
                if (!f.Live) { spare = f; continue; }
                ++active;
                if (oldest == null || f.serial < oldest.serial) oldest = f;
            }
            while (active > Limit)
            {
                oldest.Hide();
                --active;
                oldest = null;
                foreach (var f in pool) if (f.Live && (oldest == null || f.serial < oldest.serial)) oldest = f;
            }
            if (active >= Limit) return oldest;
            if (spare != null) return spare;
            var frame = new Frame(poolRoot.transform);
            pool.Add(frame);
            return frame;
        }

        int Capture(Vector3 point, Vector3 direction, float normalizedAge)
        {
            Frame frame = null;
            int count = 0;
            foreach (var r in sources)
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || !r.sprite ||
                    r.forceRenderingOff || r.color.a <= 0) continue;
                if (frame == null)
                {
                    frame = Take();
                    frame.Begin(++serial, point, group, style, normalizedAge);
                }
                var sprite = r.sprite;
                if (!shapes.TryGetValue(sprite, out var geometry))
                {
                    geometry = new Shape(sprite);
                    shapes.Add(sprite, geometry);
                }
                var m = r.transform.localToWorldMatrix * Matrix4x4.Scale(
                    new Vector3(r.flipX ? -1 : 1, r.flipY ? -1 : 1, 1));
                var part = frame.Part(count++);
                part.Set(r, geometry, m, transform.position, direction, style, group && group.enabled);
            }
            if (frame != null) frame.Show(count, block);
            return count;
        }

#if UNITY_EDITOR
        // Called by NC Tools via reflection. No animator, physics or game state mutations.
        public static bool Preview(FXManager owner)
        {
            var emitter = owner.GetComponent<NCAfterimageEmitter>();
            if (emitter && (emitter.emitting || emitter.pool.Exists(f => f.Live))) return false;
            if (!StartTrail(owner, ref emitter)) return false;
            emitter.emitting = false;
            emitter.previewing = true;
            var dir = owner.transform.lossyScale.x < 0 ? Vector3.left : Vector3.right;
            int drawn = 0;
            for (int i = emitter.Limit; i >= 1; --i)
                drawn += emitter.Capture(owner.transform.position - dir * (emitter.Spacing * i),
                    dir, (i - 1f) / emitter.Limit * .85f);
            foreach (var frame in emitter.pool)
                if (frame.Live) { frame.age *= 8; frame.life *= 8; }
            return drawn > 0;
        }
#endif

        sealed class Shape
        {
            public readonly Vector2[] local, uv;
            public readonly int[] triangles;
            public readonly Vector4 region;
            public Shape(Sprite sprite)
            {
                local = sprite.vertices;
                uv = sprite.uv;
                var ix = sprite.triangles;
                triangles = new int[ix.Length];
                for (int i = 0; i < ix.Length; ++i) triangles[i] = ix[i];
                var lo = Vector2.one;
                var hi = Vector2.zero;
                foreach (var v in uv) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                region = new Vector4(lo.x, lo.y, hi.x, hi.y);
            }
        }

        sealed class Frame
        {
            readonly GameObject root;
            readonly SortingGroup sort;
            readonly List<Surface> parts = new List<Surface>();
            Style profile;
            int used;
            public int serial;
            public float age, life;
            public bool Live => root && root.activeSelf;
            public Frame(Transform parent)
            {
                root = new GameObject("Afterimage");
                root.transform.SetParent(parent, false);
                sort = root.AddComponent<SortingGroup>();
                root.SetActive(false);
            }
            public void Begin(int number, Vector3 point, SortingGroup original, Style s, float t)
            {
                serial = number;
                profile = s;
                life = Mathf.Max(.01f, s.lifetime);
                age = t * life;
                root.transform.position = point;
                sort.enabled = original && original.enabled;
                if (sort.enabled)
                {
                    sort.sortingLayerID = original.sortingLayerID;
                    sort.sortingOrder = original.sortingOrder + Mathf.Min(-1, s.sortingOffset);
                }
            }
            public Surface Part(int index)
            {
                if (index == parts.Count) parts.Add(new Surface(root.transform));
                return parts[index];
            }
            public void Show(int count, MaterialPropertyBlock b)
            {
                used = count;
                for (int i = used; i < parts.Count; ++i) parts[i].renderer.enabled = false;
                Paint(b);
                root.SetActive(true);
            }
            public void Paint(MaterialPropertyBlock b)
            {
                float t = Mathf.Clamp01(age / life);
                var ink = profile.Tint(t);
                ink.a = Mathf.Clamp01(profile.opacity?.Evaluate(t) ?? (1 - t));
                float gain = Mathf.Max(0, profile.emission?.Evaluate(t) ?? 0f);
                float dissolve = profile.dissolveStart >= 1 ? 0 : Mathf.InverseLerp(profile.dissolveStart, 1, t);
                b.Clear();
                b.SetColor("_NCGhostInk", ink);
                b.SetColor("_NCGhostEdgeColor", profile.outlineColor);
                b.SetVector("_NCGhostStyle", new Vector4(profile.silhouette, gain, profile.innerOutline ? 1 : 0, profile.fill));
                b.SetVector("_NCGhostFade", new Vector4(dissolve, profile.blockSize, profile.directional, 0));
                for (int i = 0; i < used; ++i) parts[i].Apply(b);
            }
            public void Hide() { if (Live) root.SetActive(false); }
            public void Dispose() { foreach (var part in parts) if (part.mesh) Object.Destroy(part.mesh); }
        }

        sealed class Surface
        {
            public readonly MeshRenderer renderer;
            public readonly Mesh mesh;
            Vector3[] vertices, pixels;
            Vector4 region, step;
            Color source;
            Texture texture;
            public Surface(Transform parent)
            {
                var go = new GameObject("Afterimage part");
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = "NC Dash Pose" };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            public void Set(SpriteRenderer r, Shape shape, Matrix4x4 m, Vector3 origin,
                            Vector3 direction, Style s, bool grouped)
            {
                renderer.enabled = true;
                renderer.sharedMaterial = config.sharedMaterial;
                renderer.gameObject.layer = r.gameObject.layer;
                renderer.sortingLayerID = r.sortingLayerID;
                renderer.sortingOrder = r.sortingOrder + (grouped ? 0 : Mathf.Min(-1, s.sortingOffset));
                var sprite = r.sprite;
                source = r.color;
                texture = sprite.texture;
                region = shape.region;
                step = new Vector4(1f / texture.width, 0, 0, 1f / texture.height);
                if (vertices == null || vertices.Length != shape.local.Length)
                {
                    vertices = new Vector3[shape.local.Length];
                    pixels = new Vector3[vertices.Length];
                }
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                for (int i = 0; i < vertices.Length; ++i)
                {
                    var p = shape.local[i];
                    vertices[i] = m.MultiplyPoint3x4(p) - origin;
                    var pixel = p * sprite.pixelsPerUnit + sprite.pivot;
                    float projection = Vector3.Dot(vertices[i], direction);
                    pixels[i] = new Vector3(pixel.x, pixel.y, projection);
                    min = Mathf.Min(min, projection);
                    max = Mathf.Max(max, projection);
                }
                for (int i = 0; i < pixels.Length; ++i)
                    pixels[i].z = Mathf.InverseLerp(min, max, pixels[i].z);
                mesh.Clear();
                mesh.vertices = vertices;
                mesh.uv = shape.uv;
                mesh.SetUVs(1, pixels);
                mesh.SetIndices(shape.triangles, MeshTopology.Triangles, 0);
            }
            public void Apply(MaterialPropertyBlock b)
            {
                b.SetTexture("_MainTex", texture);
                b.SetColor("_NCGhostSource", source);
                b.SetVector("_NCGhostRegion", region);
                b.SetVector("_NCGhostStepUV", step);
                renderer.SetPropertyBlock(b);
            }
        }
    }
}
