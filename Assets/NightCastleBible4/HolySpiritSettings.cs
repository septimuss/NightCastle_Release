using UnityEngine;

[CreateAssetMenu(menuName = "Night Castle/Holy Spirit Settings")]
public sealed class HolySpiritSettings : ScriptableObject
{
    [Min(1)] public int maxAttacks = 3;
    [Min(0)] public float firstShotDelay = .5f;
    [Min(.05f)] public float attackInterval = 1f;
    [Min(.01f)] public float range = 6f, projectileSpeed = 8f, turnRate = 360f, projectileLifetime = 2f;
    public Vector2Int followOffsetPx = new Vector2Int(0, 10);
    public bool Valid => maxAttacks >= 1 && firstShotDelay >= 0 && attackInterval >= .05f &&
        range > 0 && projectileSpeed > 0 && turnRate > 0 && projectileLifetime > 0 &&
        !float.IsInfinity(firstShotDelay + attackInterval + range + projectileSpeed + turnRate + projectileLifetime);
}
