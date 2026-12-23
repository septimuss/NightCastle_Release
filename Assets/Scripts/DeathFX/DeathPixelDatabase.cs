using System;
using System.Collections.Generic;
using UnityEngine;

[PreferBinarySerialization]
public sealed class DeathPixelDatabase : ScriptableObject
{
    [Serializable]
    public class Frame
    {
        public string id, hash, key;
        public int[] pixels;
    }

    public Frame[] frames = Array.Empty<Frame>();
    Dictionary<string, Frame> index;
    // Cache hits without keeping source textures resident.
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Sprite, Frame> hits = new();
    readonly HashSet<string> warned = new();

    // No hard sprite references. Atlas clones retain their source name and rect.
    public static string Key(Sprite sprite)
    {
        Rect r = sprite.rect;
        return $"{sprite.name.Replace("(Clone)", "")}|{(int)r.x},{(int)r.y},{(int)r.width},{(int)r.height}";
    }

    public Frame Find(Sprite sprite)
    {
        if (index == null)
        {
            index = new();
            foreach (var f in frames) index.Add(f.key, f);
        }
        if (hits.TryGetValue(sprite, out var cached)) return cached;
        string key = Key(sprite);
        if (index.TryGetValue(key, out var frame))
        {
            hits.Add(sprite, frame);
            return frame;
        }
        if (warned.Add(key)) Debug.LogWarning("Death FX missing " + key);
        return null;
    }

    public static byte Noise(int x, int y)
    {
        uint v = unchecked((uint)((x & 63) + 64 * (y & 63)) + 8137u);
        v ^= v << 13;
        v ^= v >> 17;
        v ^= v << 5;
        return (byte)(v >> 8);
    }
}
