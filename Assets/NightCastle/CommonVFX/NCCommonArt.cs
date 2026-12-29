using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightCastle.CommonVFX
{
    internal static class NCCommonArt
    {
        internal const string Root = "NCCommonVFX/";
        internal const int Ppu = 16;
        internal static Material Pixel { get; private set; }
        internal static Sprite[][] Hits;
        internal static Sprite[] Back, Front, Soul, Large, Pickup, Dots;
        internal static readonly int[] Old = { 0,1,1,2,3,3,4,5 };
        [Serializable] private sealed class Options { public int hitMode = 0; }
        private static int mode, next, previous;
        private static uint seed;
        private static bool failed;
        private static Texture2D ramp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Dispose();
            failed = false;
            next = 0;
            previous = -1;
            seed = 0x57ec251u;
        }

        private static void Drop(Sprite[] clips)
        {
            if (clips == null) return;
            foreach (var s in clips) if (s) Object.Destroy(s);
        }

        private static void Dispose()
        {
            if (Hits != null) foreach (var strip in Hits) Drop(strip);
            Drop(Back); Drop(Front); Drop(Soul); Drop(Large); Drop(Pickup); Drop(Dots);
            Hits = null;
            Back = Front = Soul = Large = Pickup = Dots = null;
            if (ramp) Object.Destroy(ramp);
            if (Pixel) Object.Destroy(Pixel);
            ramp = null;
            Pixel = null;
        }

        private static Texture2D Art(string name, int w, int h)
        {
            var t = Resources.Load<Texture2D>(Root + name);
            if (!t || t.width != w || t.height != h || t.filterMode != FilterMode.Point)
                throw new InvalidOperationException("Check sheet " + name);
            return t;
        }

        private static Sprite[] Cut(Texture2D t, int size, int frames, int cols)
        {
            var a = new Sprite[frames];
            for (int i=0; i<frames; ++i)
            {
                var rect = new Rect(i % cols * size, t.height - (1+i/cols)*size, size, size);
                a[i] = Sprite.Create(t, rect, new Vector2(.5f,.5f), Ppu, 0, SpriteMeshType.FullRect);
                a[i].name = t.name + "_" + i;
                a[i].hideFlags = HideFlags.DontSave;
            }
            return a;
        }

        // Textures stay in Resources. No need to enable Read/Write or modify importers in a player.
        internal static bool Ready()
        {
            if (Pixel && Hits != null && Hits[0][0] && Hits[0][0].texture) return true;
            if (failed) return false;
            try
            {
                Dispose();
                Shader sh = Resources.Load<Shader>(Root+"Pixel");
                if (!sh || !sh.isSupported) throw new InvalidOperationException("Unlit shader unavailable");
                var json = Resources.Load<TextAsset>(Root+"Settings");
                mode = json ? Mathf.Clamp(JsonUtility.FromJson<Options>(json.text).hitMode,0,5) : 0;
                Pixel = new Material(sh) { name="NC Common Pixels", hideFlags=HideFlags.DontSave };
                Pixel.SetTexture("_Cut", Art("RevealMask",186,62));
                Hits = new Sprite[4][];
                for (int i=0;i<3;i++) Hits[i]=Cut(Art("Fx_Hit_"+"ABC"[i],180,60),30,12,6);
                Hits[3]=Cut(Art("Hit",180,30),30,6,6);
                Back=Cut(Art("GateBack",186,93),31,18,6);
                Front=Cut(Art("GateFront",186,93),31,18,6);
                Soul=Cut(Art("Soul",36,9),9,4,4);
                Large=Cut(Art("Soul10",36,9),9,4,4);
                Pickup=Cut(Art("Absorb",150,50),25,8,6);
                ramp=new Texture2D(5,1,TextureFormat.RGBA32,false) {
                    name="Soul motes",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
                ramp.SetPixels32(new Color32[] { new(12,91,81,255),new(15,155,115,255),new(30,225,141,255),
                    new(110,255,172,255),new(189,255,203,255) });
                ramp.Apply(false,false);
                Dots=Cut(ramp,1,5,5);
                return true;
            }
            catch (Exception e)
            {
                failed=true;
                Dispose();
                Debug.LogError("[NC Common VFX] 기존 효과 사용 · "+e.Message);
                return false;
            }
        }

        // Do not consume UnityEngine.Random (drops, AI). Only count actual renders, never pool prewarm.
        internal static int NextPattern()
        {
            if (mode>=2) return mode-2; // A, B, C, first mockup
            if (mode==1)
            {
                seed ^= seed<<13; seed ^= seed>>17; seed ^= seed<<5;
                previous = previous<0 ? (int)(seed%3) : (previous+1+(int)(seed&1u))%3;
                return previous;
            }
            int p=next; next=(next+1)%3; return p;
        }

        internal static Vector3 Snap(Vector3 p)
        {
            p.x=Mathf.Round(p.x*Ppu)/Ppu;
            p.y=Mathf.Round(p.y*Ppu)/Ppu;
            return p;
        }

        internal static SpriteRenderer Child(Transform parent,string name,string layer,int order)
        {
            var go=new GameObject(name);
            go.layer=parent.gameObject.layer;
            go.transform.SetParent(parent,false);
            var r=go.AddComponent<SpriteRenderer>();
            r.sharedMaterial=Pixel;
            r.sortingLayerName=layer;
            r.sortingOrder=order;
            return r;
        }
    }
}
