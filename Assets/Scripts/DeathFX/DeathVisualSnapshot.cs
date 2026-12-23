using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class DeathVisualSnapshot
{
    public struct Part
    {
        public Sprite sprite;
        public Color color;
        public Matrix4x4 matrix;
        public int layer, sorting, order;
    }

    public readonly List<Part> parts = new();
    public bool grouped;
    public int groupLayer, groupOrder;
    readonly List<SpriteRenderer> sources = new();
    SortingGroup group;

    public static bool Body(SpriteRenderer r, Transform root)
    {
        return r.transform == root || r.name.StartsWith("Sprite_") ||
            r.name.StartsWith("Weapon") || r.name.StartsWith("Body");
    }

    public void Bind(GameObject root)
    {
        parts.Clear();
        sources.Clear();
        if (!root) return;
        root.GetComponentsInChildren(true, sources);
        for (int i = sources.Count - 1; i >= 0; --i)
            if (!Body(sources[i], root.transform)) sources.RemoveAt(i);
        group = root.GetComponentInParent<SortingGroup>();
    }

    public void Capture()
    {
        bool any = false;
        foreach (var r in sources)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy || !r.sprite ||
                r.forceRenderingOff || r.color.a <= 0) continue;
            if (!any)
            {
                parts.Clear();
                grouped = group && group.enabled;
                if (grouped)
                {
                    groupLayer = group.sortingLayerID;
                    groupOrder = group.sortingOrder;
                }
                any = true;
            }
            parts.Add(new Part {
                sprite = r.sprite, color = r.color, layer = r.gameObject.layer,
                sorting = r.sortingLayerID, order = r.sortingOrder,
                matrix = r.transform.localToWorldMatrix * Matrix4x4.Scale(
                    new Vector3(r.flipX ? -1 : 1, r.flipY ? -1 : 1, 1))
            });
        }
    }
}
