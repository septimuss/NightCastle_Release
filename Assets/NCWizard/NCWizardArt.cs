using System.Collections.Generic;
using UnityEngine;

// Immutable frames are shared across spawns. No sprite bounds are used as collision data.
internal sealed class NCWizardArt
{
    readonly static Dictionary<Texture2D, NCWizardArt> cache = new Dictionary<Texture2D, NCWizardArt>();
    internal readonly Sprite[] spell, from, to, fade;
    internal static NCWizardArt Get(Texture2D body, Texture2D magic, Texture2D source, Texture2D arrival, int skin)
    {
        if (!cache.TryGetValue(body, out var art) || !art.spell[0] || !art.fade[0])
            cache[body] = art = new NCWizardArt(body, magic, source, arrival, skin);
        return art;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        foreach (var value in cache.Values)
        {
            if (value.fade[0] && value.fade[0].texture) Object.Destroy(value.fade[0].texture);
            foreach (var strip in new[]{ value.spell, value.from, value.to, value.fade })
                foreach (var sprite in strip) if (sprite) Object.Destroy(sprite);
        }
        cache.Clear();
        if (unlit) Object.Destroy(unlit);
        unlit = null;
    }
    static Material unlit;
    internal static Material Unlit
    {
        get
        {
            if (!unlit)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
                if (shader && shader.isSupported)
                    unlit = new Material(shader) { name="Wizard pixels", hideFlags=HideFlags.DontSave };
            }
            return unlit;
        }
    }

    static Sprite[] Slice(Texture2D tex, int size, int count, Vector2 pivot)
    {
        var frames = new Sprite[count];
        for (int f = 0; f < count; ++f)
        {
            var rect = new Rect(f % 10 * size, tex.height - (1 + f / 10) * size, size, size);
            frames[f] = Sprite.Create(tex, rect, pivot, 16, 0, SpriteMeshType.FullRect);
            frames[f].name = tex.name + "_" + f;
        }
        return frames;
    }

    NCWizardArt(Texture2D body, Texture2D magic, Texture2D source, Texture2D arrival, int skin)
    {
        spell = Slice(magic, 80, 150, new Vector2(.5f, .5f));
        var foot = new Vector2(.5f, 10f/48);
        from = Slice(source, 48, 30, foot);
        to = Slice(arrival, 48, 30, foot);
        // Derive the dissolve from the installed artist-editable idle cell at runtime.
        var atlas = new Texture2D(320, 96, TextureFormat.RGBA32, false);
        atlas.name = body.name + "_warp";
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        var pixels = body.GetPixels32();
        var data = new Color32[320 * 96];
        Color32 rim = new []{ new Color32(222,255,204,255),new Color32(255,220,237,255),
                              new Color32(227,255,255,255),new Color32(255,225,166,255) }[skin];
        for (int f=0; f<30; ++f)
        {
            float k = f<18 ? Mathf.Clamp01((f-6)/12f) : (30-f)/12f;
            for (int y=0; y<32; ++y)
            for (int x=0; x<32; ++x)
            {
                var c = pixels[(32+y)*96+x];
                float d = (y-2+(x*7)%5)/32f;
                if (c.a == 0 || (k>0 && (d < k || f==18))) continue;
                data[((2-f/10)*32+y)*320+f%10*32+x] = k>0 && d<k+.12f ? rim : c;
            }
        }
        atlas.SetPixels32(data);
        atlas.Apply(false,true);
        fade = Slice(atlas,32,30,new Vector2(.375f,.09375f));
    }
}
