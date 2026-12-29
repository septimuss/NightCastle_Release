using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ID 29. World-space segments are shared between the preview, light and hit test.
[DisallowMultipleComponent]
public sealed class HolyPathBeam : MonoBehaviour
{
    public const int Id = 29;
    private const float Ppu = 16f, Bias = .00625f;
    [SerializeField, Min(1)] private float maxSegmentLength = 32f;
    [SerializeField] private int orderOffset = 5;
    private enum Phase { Off, Preview, Flash }
    private Phase phase;
    public bool IsFlashing => phase == Phase.Flash;
    public bool IsPreviewing => phase == Phase.Preview;
    private double phaseStart;
    private int reflectionLimit;
    private struct Segment
    {
        public Vector2 start, end;
        public int depth;
        public bool bounces;
    }
    private readonly Segment[] path = new Segment[16];
    private int count, width, groundMask, layerId, order;
    private readonly List<Collider2D> overlaps = new List<Collider2D>(32);
    private readonly HashSet<StatsManager> struck = new HashSet<StatsManager>();
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>(70);
    private Material beamMaterial;
    private bool warnedMissingMaterial;
    private int used;
    private readonly List<Sprite> created = new List<Sprite>();
    private Sprite[] origin, reflect, terminal, marker;
    private Sprite core, glow;
    private GameObject root;
    private PlayerController player;
    private RoomManager room;
    private int roomId = -1;
    private float timer;
    private bool ready;
    private static readonly Color[] Tints = {
        new Color(1f,.73f,.24f), new Color(.31f,.87f,1f),
        new Color(.77f,.55f,1f), Color.white
    };

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        groundMask = LayerMask.GetMask("Ground");
        SpriteRenderer actor = GetComponentInChildren<SpriteRenderer>();
        if (actor) { layerId = actor.sortingLayerID; order = actor.sortingOrder; }
        root = new GameObject("Holy Path FX");
        if (gameObject.scene.IsValid() && gameObject.scene.isLoaded)
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        core = Load("core", 1)[0];
        glow = Load("glow", 1)[0];
        marker = Load("node", 2);
        origin = Load("origin", 6);
        reflect = Load("reflect", 5);
        terminal = Load("end", 4);
        ready = core && glow && AllLoaded(marker) && AllLoaded(origin)
            && AllLoaded(reflect) && AllLoaded(terminal) && groundMask != 0;
        if (!ready) Debug.LogError("Holy Path needs its six textures and the Ground layer.", this);
    }

    // Use Sanctuary's serialized unlit material for all parts, including the preview.
    // It belongs to the prefab. Never edit its tint or destroy it with the beam.
    private void EnsureBeamMaterial()
    {
        if (beamMaterial) return;
        var runtime = BibleRuntime.Current;
        var links = runtime ? runtime.links : null;
        if (!links || !links.sanctuary) links = Bible4Links.Load();
        var sanctuary = links ? links.sanctuary : null;
        if (sanctuary)
        {
            Material source = sanctuary.main ? sanctuary.main.sharedMaterial : null;
            if (!source && sanctuary.flash) source = sanctuary.flash.sharedMaterial;
            if (source && source.shader && source.shader.isSupported)
            {
                beamMaterial = source;
                return;
            }
        }

        // Keep the original rendering and combat behavior if the prefab is missing.
        if (warnedMissingMaterial) return;
        warnedMissingMaterial = true;
        Debug.LogWarning("[Holy Path] Check Bible4Links > Sanctuary > Main material. Using the default sprite material.", this);
    }

    private static bool AllLoaded(Sprite[] frames)
    {
        foreach (var frame in frames)
            if (!frame) return false;
        return true;
    }

    private Sprite[] Load(string suffix, int frames)
    {
        var result = new Sprite[frames];
        var texture = Resources.Load<Texture2D>("HolyPath/fx_holybeam_" + suffix);
        if (!texture || texture.width % frames != 0) return result;
        int w = texture.width / frames;
        for (int i = 0; i < frames; i++)
        {
            result[i] = Sprite.Create(texture, new Rect(i * w, 0, w, texture.height),
                new Vector2(.5f, .5f), Ppu, 0, SpriteMeshType.FullRect);
            if (result[i]) created.Add(result[i]);
        }
        return result;
    }

    private static int Limit(BibleCastContext ctx)
    {
        return ctx.TryGetValue(BibleAbilityEffectKey.HolyPathMastery, out float v)
            ? Mathf.Clamp(Mathf.RoundToInt(v), 1, 3) : 1;
    }

    private void Build(int limit)
    {
        width = limit == 3 ? 5 : 3;
        count = 0;
        for (int i = 0; i < 4; ++i)
        {
            Vector2 start = transform.position;
            Vector2 dir = new Vector2((i & 1) == 0 ? 1 : -1, (i & 2) == 0 ? 1 : -1).normalized;
            for (int depth = 0; depth <= limit; depth++)
            {
                Vector2 from = depth == 0 ? start : start + dir * Bias;
                RaycastHit2D hit = Physics2D.Raycast(from, dir, maxSegmentLength, groundMask);
                if (hit.collider && hit.distance <= Bias) break;
                Vector2 end = hit.collider ? hit.point : from + dir * maxSegmentLength;
                bool bounces = hit.collider && depth < limit &&
                    Mathf.Abs(Vector2.Dot(dir, hit.normal)) > .001f;
                path[count++] = new Segment { start = start, end = end, depth = depth, bounces = bounces };
                if (!bounces) break;
                dir = Vector2.Reflect(dir, hit.normal).normalized;
                start = end;
            }
        }
    }

    public void BeginPreview(BibleCastContext context)
    {
        if (!ready || !isActiveAndEnabled || phase != Phase.Off ||
            context == null || context.MagicId != Id) return;
        room = RoomManager.Instance;
        roomId = room ? room.currentRoom : -1;
        if (Invalid()) { Clear(); return; }
        reflectionLimit = Limit(context);
        Build(reflectionLimit);
        if (count == 0) { Clear(); return; }
        EnsureBeamMaterial();
        phase = Phase.Preview;
        phaseStart = Time.timeAsDouble;
        timer = 0f;
        Draw();
    }

    public void CancelPreview()
    {
        if (IsPreviewing) Clear();
    }

    public bool Fire(BibleCastContext context, int power)
    {
        if (!IsPreviewing || !isActiveAndEnabled || Invalid() || count == 0 ||
            context == null || context.MagicId != Id || power <= 0 ||
            Limit(context) != reflectionLimit) return false;

        // Use exactly the last displayed segments. Only the enemy query runs now.
        phase = Phase.Flash;
        phaseStart = Time.timeAsDouble;
        timer = 0f;
        Draw();
        ResolveHits(power);
        return true;
    }

    private bool Invalid()
    {
        return !player || !player.isActiveAndEnabled || player.dead || !root ||
            (roomId >= 0 && (!room || room.currentRoom != roomId));
    }

    private void ResolveHits(int power)
    {
        struck.Clear();
        var filter = new ContactFilter2D { useTriggers = true };
        for (int i = 0; i < count; i++)
        {
            Segment s = path[i];
            Vector2 diff = s.end - s.start;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            overlaps.Clear();
            Physics2D.OverlapBox((s.start + s.end) * .5f,
                new Vector2(diff.magnitude, width / Ppu), angle, filter, overlaps);
            foreach (var collider in overlaps)
            {
                if (!collider || !collider.CompareTag("Enemy")) continue;
                StatsManager target = collider.GetComponentInParent<StatsManager>();
                if (!target || !target.isActiveAndEnabled ||
                    target.stats.currentHp <= 0 || target.IgnoreHit || !struck.Add(target)) continue;
                int damage = target.DamageCaculator(power, target.stats.def, true, false);
                target.TryEnterDamageGate(damage, diff.normalized, 0f, 0f, true);
            }
        }
        overlaps.Clear();
        struck.Clear();
    }

    private void LateUpdate()
    {
        if (phase == Phase.Off) return;
        if (Invalid() || (IsPreviewing && player.damaged))
        {
            Clear();
            return;
        }

        timer = (float)(Time.timeAsDouble - phaseStart);
        if (IsPreviewing)
        {
            // Follow moving platforms until release. Keep the flash fixed in world space.
            if (Time.deltaTime > 0f) Build(reflectionLimit);
        }
        else if (timer >= .36f)
        {
            Clear();
            return;
        }
        Draw();
    }

    private SpriteRenderer Rent(Sprite sprite, Vector2 pos, int offset, Color tint)
    {
        if (used == pool.Count)
        {
            GameObject obj = new GameObject("HolyPath part");
            obj.layer = gameObject.layer;
            obj.transform.SetParent(root.transform, false);
            var part = obj.AddComponent<SpriteRenderer>();
            part.enabled = false;
            pool.Add(part);
        }
        var r = pool[used++];
        // Bind on first use and reactivation. Preserve each reflection's RGB and fade.
        if (!r.enabled && beamMaterial) r.sharedMaterial = beamMaterial;
        r.sprite = sprite;
        r.color = tint;
        r.sortingLayerID = layerId;
        r.sortingOrder = order + orderOffset + offset;
        r.drawMode = SpriteDrawMode.Simple;
        r.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, transform.position.z), Quaternion.identity);
        r.transform.localScale = Vector3.one;
        r.enabled = true;
        return r;
    }

    private void Strip(Segment s, Sprite sprite, float pixels, int offset, Color color)
    {
        Vector2 diff = s.end - s.start;
        var r = Rent(sprite, (s.start + s.end) * .5f, offset, color);
        r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
        r.transform.localScale = new Vector3(diff.magnitude * Ppu / sprite.rect.width,
            pixels / sprite.rect.height, 1f);
    }

    private void Draw()
    {
        used = 0;
        bool flash = phase == Phase.Flash;
        float fade = flash ? 1f - Mathf.InverseLerp(.12f, .36f, timer) : 1f;
        for (int i = 0; i < count; i++)
        {
            Segment s = path[i];
            Color tint = Tints[s.depth];
            if (!flash)
            {
                tint.a = .83f;
                // The solid mask spans the entire segment, just like the flash.
                Strip(s, core, 1f, 0, tint);
                if (s.bounces) Rent(marker[(int)(timer * 6) % 2], s.end, 2, Color.white);
                continue;
            }
            tint.a = fade;
            Strip(s, glow, width + 9, 0, tint);
            Strip(s, core, width, 1, tint);
            Strip(s, core, width - 2, 2, new Color(1, 1, 1, fade));
            var sheet = s.bounces ? reflect : terminal;
            int frame = (int)(timer * (s.bounces ? 20 : 16));
            if (frame < sheet.Length) Rent(sheet[frame], s.end, 3, Color.white);
        }
        int f = (int)(timer * 18);
        if (flash && count > 0 && f < origin.Length) Rent(origin[f], path[0].start, 4, Color.white);
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
    }

    private void Clear()
    {
        phase = Phase.Off;
        count = 0;
        room = null;
        roomId = -1;
        foreach (var rendererPart in pool) if (rendererPart) rendererPart.enabled = false;
    }

    private void OnDisable() => Clear();
    private void OnDestroy()
    {
        if (root) Destroy(root);
        foreach (var sprite in created) if (sprite) Destroy(sprite);
    }
}
