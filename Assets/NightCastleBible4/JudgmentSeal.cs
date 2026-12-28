using System;
using System.Collections.Generic;
using UnityEngine;
using NightCastle.Bible4;

internal sealed class JudgmentSeal
{
    private readonly BibleRuntime owner;
    private readonly BibleCastContext cast;
    private readonly Collider2D floor;
    private readonly Vector3 anchor;
    private readonly float duration;
    private readonly int power, tickPower, count;
    private int nextSound = 1, ticks;
    private double age;
    private bool burst;
    private BibleEffectView seal, field;
    private readonly List<Collider2D> hits = new List<Collider2D>(24);
    private readonly HashSet<(int,int)> struck = new HashSet<(int,int)>();
    internal static bool Ground(Collider2D body, out RaycastHit2D ground)
    {
        var b = body.bounds;
        var mask = new ContactFilter2D { useTriggers = false };
        mask.SetLayerMask(BibleTargets.Terrain);
        var results = new List<RaycastHit2D>(4);
        Physics2D.Raycast(new Vector2(b.center.x,b.min.y+.03f),Vector2.down,mask,results,2.03f);
        foreach (var hit in results)
            if (hit.normal.y > .3f && hit.distance > 0 && !hit.collider.transform.IsChildOf(body.transform))
            { ground = hit; return true; }
        ground = default;
        return false;
    }
    internal JudgmentSeal(BibleRuntime b, RaycastHit2D hit, BibleCastContext c, int mp, Func<BibleCastContext,int,int> resolve)
    {
        owner = b; cast = c; floor = hit.collider;
        anchor = floor.transform.InverseTransformPoint(hit.point);
        duration = c.Duration;
        power = resolve(c, Mathf.RoundToInt(mp*c.DamageRatio));
        tickPower = resolve(c, Mathf.RoundToInt(mp*c.DamageRatio*.1f));
        if (c.TryGetValue(BibleAbilityEffectKey.JudgmentFieldSeconds, out float seconds))
            count = Mathf.RoundToInt(seconds / c.Tick);
        seal = UnityEngine.Object.Instantiate(b.links.judgment, hit.point, Quaternion.identity);
        seal.Play(c.Level);
    }
    private void Box(Vector2 p, Vector2 size, int damage)
    {
        hits.Clear();
        Physics2D.OverlapBox(p, size, 0, BibleTargets.All, hits);
        foreach (var hit in hits)
        {
            var e = BibleTargets.From(hit);
            if (e && struck.Add((e.GetInstanceID(), e.SpawnGeneration)))
                BibleTargets.Hit(e, damage, Vector2.up);
        }
    }
    internal bool Step(float dt)
    {
        if (!floor || !floor.enabled || !floor.gameObject.activeInHierarchy) { Close(); return false; }
        Vector3 p = floor.transform.TransformPoint(anchor);
        age += dt;
        seal.transform.position = p;
        if (field) field.transform.position = p;
        while (nextSound < 3 && age + 1e-6 >= nextSound * duration / 3f)
            seal.SetJudgmentTime(nextSound++);
        if (!burst && age + 1e-6 >= duration)
        {
            burst = true;
            seal.SetJudgmentTime(3);
            struck.Clear();
            Box(p + Vector3.up*2, new Vector2(1,4), power);
            Box(p + Vector3.up*2.5f, new Vector2(3,1), power);
            if (count > 0)
            {
                field = UnityEngine.Object.Instantiate(owner.links.field, p, Quaternion.identity);
                field.Play(cast.Level);
            }
        }
        if (!burst) return true;
        seal.SetJudgmentTime(3f + Mathf.Max(0,(float)age-duration));
        while (ticks < count && age + 1e-6 >= duration + (ticks+1)*cast.Tick)
        {
            ++ticks;
            struck.Clear();
            Box(p + Vector3.up*.5f, new Vector2(3,1), tickPower);
        }
        if (age + 1e-6 < duration + .5f || ticks < count) return true;
        Close();
        return false;
    }
    internal void Close() { BibleRuntime.Remove(seal); BibleRuntime.Remove(field); }
}
