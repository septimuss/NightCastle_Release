using UnityEngine;

// No serialized links to scene objects. The sprite rects are in logical pixels.
public static class NCVfxArt
{
    public const int Ppu = 16;

    // Bible_Sanctuary's ring and guard flash both use the same unlit material.
    // Borrow the serialized asset. Never edit, clone or destroy the material.
    private static Material sanctuaryMaterial;
    private static bool reportedMissingMaterial;

    private static bool EnsureMaterial()
    {
        if (sanctuaryMaterial) return true;

        var runtime = BibleRuntime.Current;
        var links = runtime && runtime.links ? runtime.links : Bible4Links.Load();
        var sanctuary = links ? links.sanctuary : null;
        if (sanctuary)
        {
            Material source = sanctuary.main ? sanctuary.main.sharedMaterial : null;
            if (!source && sanctuary.flash) source = sanctuary.flash.sharedMaterial;
            if (source && source.shader && source.shader.isSupported)
            {
                sanctuaryMaterial = source;
                return true;
            }
        }
        if (!reportedMissingMaterial)
        {
            reportedMissingMaterial = true;
            Debug.LogWarning("[Bible VFX 5] Check Bible4Links > Sanctuary > Main material. Keeping the original effects.");
        }
        return false;
    }

    public sealed class Strip
    {
        public readonly string Key;
        public readonly int Width, Height, Count, Columns, AnchorY;
        public int TextureWidth => Width * Columns;
        public int TextureHeight => Height * ((Count + Columns - 1) / Columns);
        private Sprite[] frames;
        internal Strip(string key, int w, int h, int top, int n, int cols)
        {
            Key = key;
            Width = w;
            Height = h;
            Count = n;
            Columns = cols;
            AnchorY = top;
        }

        internal bool Load()
        {
            // Fail before replacing the old visual if the reference is missing.
            if (!EnsureMaterial()) return false;
            if (frames != null && frames[0] && frames[0].texture) return true;
            Texture2D texture = Resources.Load<Texture2D>("NCBibleVFX5/" + Key);
            if (!texture || texture.width != TextureWidth || texture.height != TextureHeight)
            {
                Debug.LogWarning("[Bible VFX 5] Missing or resized sheet: " + Key);
                return false;
            }
            texture.filterMode = FilterMode.Point;
            var items = new Sprite[Count];
            var pivot = new Vector2(.5f, 1f - (float)AnchorY / Height);
            for (int i = 0; i < Count; ++i)
            {
                var rect = new Rect(i % Columns * Width, TextureHeight - (i / Columns + 1) * Height, Width, Height);
                items[i] = Sprite.Create(texture, rect, pivot, Ppu, 0, SpriteMeshType.FullRect);
                if (!items[i]) return false;
                items[i].name = Key + "_" + i;
            }
            frames = items;
            return true;
        }
        internal Sprite At(int i) => frames[Mathf.Clamp(i, 0, Count - 1)];
        internal Sprite Loop(int i) => At(i % Count);
        internal Sprite Once(int i) => i >= 0 && i < Count ? At(i) : null;
        internal void Release()
        {
            if (frames == null) return;
            foreach (Sprite frame in frames) if (frame) Object.Destroy(frame);
            frames = null;
        }
    }

    public static readonly Strip Ray0 = new Strip("Ray0", 96, 320, 160, 40, 10);
    public static readonly Strip Heal0 = new Strip("Heal0", 80, 80, 68, 20, 5);
    public static readonly Strip Orb0 = new Strip("Orb0", 96, 56, 28, 15, 5);
    public static readonly Strip Grow0 = new Strip("Grow0", 96, 56, 28, 6, 3);
    public static readonly Strip Shield0 = new Strip("Shield0", 24, 24, 12, 16, 8);
    public static readonly Strip Fire0 = new Strip("Fire0", 48, 48, 40, 32, 8);
    public static readonly Strip Ray1 = new Strip("Ray1", 96, 320, 160, 40, 10);
    public static readonly Strip Heal1 = new Strip("Heal1", 80, 80, 68, 20, 5);
    public static readonly Strip Orb1 = new Strip("Orb1", 96, 56, 28, 15, 5);
    public static readonly Strip Grow1 = new Strip("Grow1", 96, 56, 28, 6, 3);
    public static readonly Strip Shield1 = new Strip("Shield1", 24, 24, 12, 16, 8);
    public static readonly Strip Fire1 = new Strip("Fire1", 48, 48, 40, 32, 8);
    public static readonly Strip Ray2 = new Strip("Ray2", 96, 320, 160, 40, 10);
    public static readonly Strip Heal2 = new Strip("Heal2", 80, 80, 68, 20, 5);
    public static readonly Strip Orb2 = new Strip("Orb2", 96, 56, 28, 15, 5);
    public static readonly Strip Grow2 = new Strip("Grow2", 96, 56, 28, 6, 3);
    public static readonly Strip Shield2 = new Strip("Shield2", 24, 24, 12, 16, 8);
    public static readonly Strip Fire2 = new Strip("Fire2", 48, 48, 40, 32, 8);
    public static readonly Strip HealLoop = new Strip("HealLoop", 56, 48, 42, 32, 8);
    public static readonly Strip HealTick = new Strip("HealTick", 64, 56, 44, 10, 5);
    public static readonly Strip HealLast = new Strip("HealLast", 64, 56, 44, 10, 5);
    public static readonly Strip Swords = new Strip("Swords", 96, 104, 76, 17, 6);
    public static readonly Strip FireEnd = new Strip("FireEnd", 56, 56, 36, 8, 4);
    public static readonly Strip Trail0 = new Strip("Trail0", 64, 64, 32, 64, 8);
    public static readonly Strip Trail1 = new Strip("Trail1", 64, 64, 32, 64, 8);
    public static readonly Strip ShieldStart = new Strip("ShieldStart", 32, 32, 16, 5, 5);
    public static readonly Strip Block = new Strip("Block", 64, 64, 32, 9, 3);
    public static readonly Strip Expire = new Strip("Expire", 48, 48, 24, 9, 3);
    public static readonly Strip[] All = {
        Ray0, Heal0, Orb0, Grow0, Shield0, Fire0, Ray1, Heal1, Orb1, Grow1, Shield1, Fire1, Ray2, Heal2, Orb2, Grow2, Shield2, Fire2, HealLoop, HealTick, HealLast, Swords, FireEnd, Trail0, Trail1, ShieldStart, Block, Expire
    };

    internal static readonly Strip[] Rays = { Ray0, Ray1, Ray2 };
    internal static readonly Strip[] Orbs = { Orb0, Orb1, Orb2 };
    internal static readonly Strip[] Growth = { Grow0, Grow1, Grow2 };
    internal static readonly Strip[] Shields = { Shield0, Shield1, Shield2 };
    internal static readonly Strip[] Prayers = { Heal0, Heal1, Heal2 };
    internal static readonly Strip[] Flames = { Fire0, Fire1, Fire2 };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void NewSession()
    {
        sanctuaryMaterial = null;
        reportedMissingMaterial = false;
        foreach (Strip strip in All) strip.Release();
    }

    internal static int Tick(double start) => Mathf.Max(0, Mathf.FloorToInt((float)((Time.timeAsDouble - start) * 20.0) + .0001f));

    internal static Vector3 Snap(Vector3 p)
    {
        p.x = Mathf.Round(p.x * Ppu) / Ppu;
        p.y = Mathf.Round(p.y * Ppu) / Ppu;
        return p;
    }

    internal static SpriteRenderer Layer(Transform parent, string label, int order, string sortingLayer = "Player")
    {
        var go = new GameObject("BibleVFX5_" + label);
        if (parent) go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.enabled = false;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        return renderer;
    }

    internal static void Show(SpriteRenderer layer, Sprite image, bool flip = false)
    {
        if (!layer) return;
        // Both new and recycled renderers enter here before their first frame.
        if (image && !layer.enabled)
        {
            if (!EnsureMaterial()) return;
            layer.sharedMaterial = sanctuaryMaterial;
            layer.color = Color.white;
        }
        if (layer.sprite != image) layer.sprite = image;
        layer.flipX = flip;
        layer.enabled = image != null;
    }

    // The parent may be flipped, orbiting or scaled by a Bible milestone.
    // Compensate only this presentation child. The colliders stay untouched.
    internal static void Align(Transform parent, Transform child)
    {
        Vector3 scale = parent.lossyScale;
        child.localScale = new Vector3(
            Mathf.Abs(scale.x) > .0001f ? 1f / scale.x : 1f,
            Mathf.Abs(scale.y) > .0001f ? 1f / scale.y : 1f, 1);
        child.rotation = Quaternion.identity;
        child.position = Snap(parent.position);
    }
}
