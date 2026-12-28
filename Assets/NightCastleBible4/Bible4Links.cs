using UnityEngine;
using NightCastle.Bible4;

public sealed class Bible4Links : ScriptableObject
{
    public BibleEffectView sanctuary, spirit, star, judgment, field;
    public HolySpiritSettings settings;
    public Sprite graceIcon;
    public static Bible4Links Load() => Resources.Load<Bible4Links>("Bible4Links");
}
