using UnityEngine;

public sealed class DeathEffectProfile : ScriptableObject
{
    [Min(0)] public float pose = .03f, flash = .08f, hold = .04f;
    [Min(.001f)] public float dissolve = .22f, lifetime = .30f;
    [Range(1,400)] public int budget = 48;
    [Range(1,3)] public int maxPixels = 2;
    public float drift = 1.1f, rise = 1.8f;
    public Color white = Color.white;
    public bool unscaled;
    public float StartDissolve => pose + flash + hold;
    public float Duration => StartDissolve + dissolve + lifetime;
}
