using System;
using System.Collections.Generic;
using UnityEngine;
using NightCastle.Bible4;
using Object = UnityEngine.Object;

internal sealed class HolySpiritCompanion
{
    internal readonly struct Config
    {
        public readonly float interval, range, speed, turn, life;
        public readonly Vector2 offset;
        public Config(HolySpiritSettings s)
        {
            interval=s.attackInterval; range=s.range; speed=s.projectileSpeed;
            turn=s.turnRate; life=s.projectileLifetime; offset=(Vector2)s.followOffsetPx / 16f;
        }
    }
    private readonly BibleRuntime owner;
    private readonly BibleEffectView view;
    private readonly BibleCastContext cast;
    private readonly SpiritShots shots;
    private readonly Config config;
    private readonly int power;
    private int remaining;
    private float wait;
    private double elapsed;
    private readonly List<Collider2D> nearby = new List<Collider2D>(32);
    private readonly HashSet<(int,int)> seen = new HashSet<(int,int)>();
    private readonly List<(float distance,int id,EnemyController enemy)> candidates = new List<(float,int,EnemyController)>();
    internal bool Valid => view && view.leftMuzzle && view.rightMuzzle;

    internal HolySpiritCompanion(BibleRuntime b, BibleCastContext c, int mp, Func<BibleCastContext,int,int> resolve, SpiritShots pool)
    {
        owner = b; cast = c; shots = pool;
        config = new Config(b.settings);
        wait = b.settings.firstShotDelay;
        remaining = b.settings.maxAttacks;
        power = resolve(c,Mathf.RoundToInt(mp*c.DamageRatio));
        view = Object.Instantiate(b.links.spirit, Position(), Quaternion.identity);
        view.Play(c.Level);
    }
    private Vector3 Position()
    {
        Bounds box = owner.torso.bounds;
        Vector2 pos = owner.head ? (Vector2)owner.head.position : new Vector2(box.center.x,box.max.y);
        return pos + config.offset;
    }
    internal bool Step(float dt)
    {
        elapsed += dt;
        if (!view || !owner.torso || elapsed + 1e-6 >= cast.Duration) { Close(); return false; }
        view.transform.position = Position();
        wait -= dt;
        if (wait > .000001f) return true;
        wait = config.interval;
        Vector2 origin = view.transform.position;
        candidates.Clear(); seen.Clear(); nearby.Clear();
        Physics2D.OverlapCircle(origin, config.range, BibleTargets.All, nearby);
        foreach (var collider in nearby)
        {
            var enemy = BibleTargets.From(collider);
            if (!enemy || !seen.Add((enemy.GetInstanceID(),enemy.SpawnGeneration))) continue;
            Vector2 p = BibleTargets.Center(enemy);
            float distance = (p-origin).sqrMagnitude;
            if (distance > config.range*config.range || Physics2D.Linecast(origin,p,BibleTargets.Terrain)) continue;
            candidates.Add((distance,enemy.GetInstanceID(),enemy));
        }
        if (candidates.Count == 0) return true;
        candidates.Sort((a,b) => a.distance != b.distance ? a.distance.CompareTo(b.distance) : a.id.CompareTo(b.id));
        bool pair = cast.HasEffect(BibleAbilityEffectKey.SpiritExtraShot);
        view.transform.position = Position();
        if (!shots.Volley(owner.links.star, cast, config, power,
            pair ? view.leftMuzzle.position : view.transform.position, candidates[0].enemy,
            view.rightMuzzle.position, pair ? candidates[Math.Min(1,candidates.Count-1)].enemy : null)) return true;
        view.Fire();
        if (--remaining > 0) return true;
        Close();
        return false;
    }
    internal void Close() => BibleRuntime.Remove(view);
}

// The projectile controller holds the combat snapshot. Swept motion has one owner and no second trigger path.
internal sealed class SpiritShots
{
    private sealed class Shot
    {
        internal BibleEffectView view;
        internal ProjectileController projectile;
        internal EnemyController target;
        internal int generation;
        internal Vector2 dir;
        internal float age;
        internal HolySpiritCompanion.Config config;
        internal SpriteRenderer[] trail = new SpriteRenderer[3];
    }
    private readonly Stack<Shot> idle = new Stack<Shot>();
    private readonly List<Shot> active = new List<Shot>();
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(24);

    private Shot Borrow(BibleEffectView prefab)
    {
        while (idle.Count > 0)
        {
            var s = idle.Pop();
            if (s.view) return s;
        }
        if (!prefab || !prefab.GetComponent<ProjectileController>()) return null;
        var v = Object.Instantiate(prefab);
        v.gameObject.SetActive(false);
        var shot = new Shot { view = v, projectile = v.GetComponent<ProjectileController>() };
        for (int i=0; i<shot.trail.Length; ++i)
        {
            var trail = new GameObject("Spirit trail").AddComponent<SpriteRenderer>();
            trail.transform.SetParent(v.transform,false);
            trail.sortingLayerID = v.main.sortingLayerID;
            trail.sortingOrder = v.main.sortingOrder - 1;
            trail.color = new Color(1,1,1,.45f-.12f*i);
            shot.trail[i] = trail;
        }
        return shot;
    }
    internal bool Volley(BibleEffectView prefab, BibleCastContext c, HolySpiritCompanion.Config cfg, int power,
                        Vector2 left, EnemyController one, Vector2 right, EnemyController two)
    {
        Shot a = Borrow(prefab), b = two ? Borrow(prefab) : null;
        if (a == null || (two && b == null))
        {
            if (a != null) idle.Push(a);
            if (b != null) idle.Push(b);
            return false;
        }
        Launch(a,left,one);
        if (b != null) Launch(b,right,two);
        return true;

        void Launch(Shot s, Vector2 pos, EnemyController enemy)
        {
            s.view.transform.SetPositionAndRotation(pos,Quaternion.identity);
            s.view.gameObject.SetActive(true);
            s.projectile.ConfigureBibleCast(c,power);
            s.projectile.power = power;
            s.config = cfg;
            s.age = 0;
            s.target = c.HasEffect(BibleAbilityEffectKey.SpiritHoming) ? enemy : null;
            s.generation = enemy.SpawnGeneration;
            s.dir = (BibleTargets.Center(enemy)-pos).normalized;
            if (s.dir == Vector2.zero) s.dir = Vector2.down;
            s.view.Play(c.Level);
            foreach (var r in s.trail) { r.enabled = s.target != null; r.sprite = s.view.frames[0]; r.transform.position = pos; }
            active.Add(s);
        }
    }
    private bool Fly(Shot s,float dt)
    {
        Vector2 start = s.view.transform.position;
        var cfg = s.config;
        float move = Mathf.Min(dt, cfg.life-s.age);
        if (s.target && (!s.target.isActiveAndEnabled || !s.target.CanReceiveBibleHit || !s.target.statsManager ||
            s.target.SpawnGeneration != s.generation || s.target.statsManager.stats.currentHp <= 0)) s.target=null;
        if (s.target)
        {
            Vector2 to = BibleTargets.Center(s.target)-start;
            float limit = move*cfg.turn;
            float angle = Mathf.Clamp(Vector2.SignedAngle(s.dir,to),-limit,limit);
            s.dir = Quaternion.Euler(0,0,angle) * (Vector3)s.dir;
        }
        float distance = cfg.speed*move;
        hits.Clear();
        Physics2D.CircleCast(start,.16f,s.dir,BibleTargets.All,hits,distance);
        foreach (var hit in hits)
        {
            if (!hit.collider) continue;
            if (!hit.collider.isTrigger && (BibleTargets.Terrain & (1<<hit.collider.gameObject.layer))!=0) return false;
            var e = BibleTargets.From(hit.collider);
            if (!e) continue;
            BibleTargets.Hit(e,s.projectile.power,s.dir);
            var pool = ObjectPoolManager.instance;
            if (pool && pool.HasPool("Fx_Hit")) pool.GetGo("Fx_Hit",hit.point);
            return false;
        }
        s.view.transform.position = start + s.dir*distance;
        for (int j=0;j<s.trail.Length;++j)
        {
            var t=s.trail[j];
            if (!t.enabled) break;
            t.transform.position = (Vector2)s.view.transform.position - s.dir*Mathf.Min((j+1)*.16f,(s.age+move)*cfg.speed);
            t.sprite=s.view.main.sprite;
        }
        s.age += move;
        return s.age < cfg.life;
    }
    internal void Step(float dt)
    {
        for (int i=active.Count-1;i>=0;--i)
            if (!active[i].view || !Fly(active[i],dt)) Release(i);
    }
    private void Release(int i)
    {
        var s = active[i];
        active.RemoveAt(i);
        if (!s.view) return;
        s.target=null; s.generation=0; s.age=0; s.dir=Vector2.zero; s.config=default;
        foreach (var t in s.trail) { t.enabled=false; t.sprite=null; t.transform.localPosition=Vector3.zero; }
        s.projectile.CleanUp();
        idle.Push(s);
    }
    internal void Clear() { while (active.Count>0) Release(active.Count-1); }
    internal void Dispose() { Clear(); while (idle.Count>0) BibleRuntime.Remove(idle.Pop().view); }
}
