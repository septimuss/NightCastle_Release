using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(30000), DisallowMultipleComponent]
public sealed class GraceVisual : MonoBehaviour
{
    [Range(0,1)] public float opacity=.45f;
    public SpriteRenderer[] parts;
    private readonly Dictionary<SpriteRenderer,(float original,float shown)> applied = new();
    private readonly List<SpriteRenderer> live = new();
    private bool cloaked;

    public static bool BodyPart(SpriteRenderer r, Transform root)
    {
        if (!r || r.GetComponentInParent<ProjectileController>() || r.GetComponentInParent<Canvas>()) return false;
        for (Transform t=r.transform;t && t!=root;t=t.parent)
        {
            string name=t.name.ToLowerInvariant();
            if (name.StartsWith("fx") || name.Contains("effect") || name.Contains("particle") ||
                name.Contains("shadow") || name.Contains("trail") || name.Contains("lamp") ||
                name.Contains("aim") || name.Contains("hud") || name.Contains("hitbox") ||
                name.Contains("attackcollider")) return false;
        }
        return !r.GetComponentInParent<NightCastle.Bible4.BibleEffectView>();
    }
    public void SetGrace(bool on)
    {
        Restore();
        cloaked=on;
        if (on) Apply();
    }
    void Restore()
    {
        foreach (var pair in applied)
        {
            var r=pair.Key;
            if (!r) continue;
            Color color=r.color;
            if (Mathf.Abs(color.a-pair.Value.shown)>.0001f) continue;
            color.a=pair.Value.original;
            r.color=color;
        }
        applied.Clear();
    }
    void Apply()
    {
        GetComponentsInChildren(true,live);
        foreach (var r in live)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (parts != null && parts.Length>0 && System.Array.IndexOf(parts,r)<0 &&
                !IsEquipment(r.transform)) continue;
            if (!BodyPart(r,transform)) continue;
            Color c=r.color;
            float alpha=c.a;
            c.a*=opacity;
            r.color=c;
            applied[r]=(alpha,r.color.a);
        }
    }
    bool IsEquipment(Transform t)
    {
        for (;t && t!=transform;t=t.parent)
        {
            string n=t.name.ToLowerInvariant();
            if (n.Contains("weapon") || n.Contains("bow") || n.Contains("arm") || n.Contains("cloak")) return true;
        }
        return false;
    }
    void Update() { if (cloaked) Restore(); }
    void LateUpdate() { if (cloaked) { Restore(); Apply(); } }
    void OnDisable() => SetGrace(false);
}
