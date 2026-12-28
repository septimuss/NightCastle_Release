using System;
using System.Collections.Generic;
using UnityEngine;
using NightCastle.Bible4;

[DisallowMultipleComponent, DefaultExecutionOrder(200)]
public sealed class BibleRuntime : MonoBehaviour
{
    public Bible4Links links;
    public HolySpiritSettings settings;
    public Transform head;
    public Collider2D torso;
    private PlayerController owner;
    private GraceVisual visual;
    private SanctuaryZone sanctuary;
    private HolySpiritCompanion spirit;
    private JudgmentSeal judgment;
    private readonly SpiritShots shots = new SpiritShots();
    private AudioSource cues;
    private bool paused;
    private int graceTicket;
    public string LastGraceEnd { get; private set; }
    internal void Cue(AudioClip clip,float volume)
    {
        if (!cues)
        {
            cues = gameObject.AddComponent<AudioSource>();
            cues.playOnAwake = false;
            cues.spatialBlend = 0;
        }
        cues.PlayOneShot(clip,volume);
    }
    private float graceLeft;
    private int serial, pending, pendingId, pendingRoom;
    private bool releasing;
    private RoomManager rooms;
    private int room;
    public static BibleRuntime Current { get; private set; }
    public bool GraceActive => graceTicket != 0 && graceLeft > 0f;
    public bool Judging => judgment != null;
    public static bool NewId(int id) => id == 31 || id == 33 || id == 35 || id == 36;
    private static RoomManager world;
    private static RoomManager World => world ? world : (world = FindFirstObjectByType<RoomManager>());
    public static int Room => World ? world.currentRoom : -1;
    public static BibleRuntime Get(PlayerController pc)
    {
        if (!pc) return null;
        if (!pc.TryGetComponent(out BibleRuntime b)) b = pc.gameObject.AddComponent<BibleRuntime>();
        return b;
    }

    void Awake()
    {
        owner = GetComponent<PlayerController>();
        if (!links) links = Bible4Links.Load();
        if (!settings && links) settings = links.settings;
        if (!torso) torso = GetComponent<BoxCollider2D>();
        if (!torso) torso = GetComponent<Collider2D>();
        if (!TryGetComponent(out visual)) visual = gameObject.AddComponent<GraceVisual>();
    }
    void OnEnable()
    {
        if (Current && Current != this) Current.Clear();
        Current = this;
        BindRoom();
    }
    void BindRoom()
    {
        if (rooms) rooms.RoomChanged -= OnRoom;
        rooms = World;
        room = rooms ? rooms.currentRoom : -1;
        if (rooms) rooms.RoomChanged += OnRoom;
    }
    void OnRoom(object sender, RoomManager.RoomArgs e) { Clear(); room = e.RoomId; }
    void OnDisable()
    {
        if (rooms) rooms.RoomChanged -= OnRoom;
        Clear();
        if (Current == this) Current = null;
    }
    void OnDestroy() => shots.Dispose();
    public void Clear()
    {
        if (cues) cues.Stop();
        paused = false;
        Cancel();
        if (sanctuary) sanctuary.Close();
        sanctuary = null;
        spirit?.Close();
        spirit = null;
        judgment?.Close();
        judgment = null;
        shots.Clear();
        Reveal("cleanup");
    }
    public void Cancel() { pending = pendingId = 0; releasing = false; }
    public int Enter(int id)
    {
        Cancel();
        if (!NewId(id) || !isActiveAndEnabled || !owner || owner.dead || owner.damaged) return 0;
        pendingRoom = Room;
        pendingId = id;
        return pending = ++serial;
    }
    public void Exit(int id, int ticket, bool finished)
    {
        if (ticket == 0 || pending != ticket || pendingId != id || releasing) return;
        if (!finished || pendingRoom != Room || !owner || !owner.isActiveAndEnabled ||
            owner.dead || owner.damaged || !isActiveAndEnabled) { Cancel(); return; }
        releasing = true;
        try { owner.TryMagicCast(id); }
        finally { Cancel(); }
    }

    private static bool Art(BibleEffectView v,int frames,int extra)
    {
        if (!v || !v.main || v.frames == null || v.frames.Length != frames ||
            (extra > 0 && (!v.accent || v.extra == null || v.extra.Length != extra))) return false;
        foreach (var sprite in v.frames) if (!sprite) return false;
        for (int i=0;i<extra;i++) if (!v.extra[i]) return false;
        return true;
    }

    public bool Ready(BibleCastContext c)
    {
        if (!isActiveAndEnabled || !owner || !owner.isActiveAndEnabled || owner.dead || owner.damaged ||
            !torso || !torso.enabled || !links || c == null || c.Duration <= 0) return false;
        switch (c.MagicId)
        {
            case 31: return c.MagicType == EMagicType.shield && Art(links.sanctuary,3,5) && links.sanctuary.flash &&
                links.sanctuary.GetComponent<SanctuaryZone>() && links.sanctuary.GetComponent<CircleCollider2D>();
            case 33: return c.MagicType == EMagicType.grace;
            case 35: return c.MagicType == EMagicType.spirit && settings && settings.Valid &&
                Art(links.spirit,6,0) && links.spirit.leftMuzzle && links.spirit.rightMuzzle &&
                Art(links.star,3,0) && links.star.GetComponent<ProjectileController>();
            case 36: return c.MagicType == EMagicType.judgment && !Judging && Art(links.judgment,11,3) &&
                Art(links.field,4,0) && c.Tick > 0 && JudgmentSeal.Ground(torso, out _);
            default: return false;
        }
    }

    public bool Apply(BibleCastContext c, int mp, Func<BibleCastContext,int,int> resolve)
    {
        if (!releasing || pending == 0 || pendingId != c.MagicId || !Ready(c)) return false;
        int ticket = pending;
        pending = 0;
        if (!rooms) BindRoom();
        switch (c.MagicId)
        {
            case 31:
                var next = Instantiate(links.sanctuary, torso.bounds.center, Quaternion.identity).GetComponent<SanctuaryZone>();
                if (!next.Open(this, c, ticket)) { next.Close(); return false; }
                if (sanctuary) sanctuary.Close();
                sanctuary = next;
                return true;
            case 33:
                graceLeft = c.Duration;
                graceTicket = ticket;
                LastGraceEnd = null;
                visual.SetGrace(true);
                ShowIcon(true);
                EnemySightCheck.ReevaluateAll();
                Laser.ResetStatues();
                return true;
            case 35:
                var companion = new HolySpiritCompanion(this, c, mp, resolve, shots);
                if (!companion.Valid) { companion.Close(); return false; }
                spirit?.Close();
                spirit = companion;
                return true;
            case 36:
                if (!JudgmentSeal.Ground(torso, out var ground)) return false;
                judgment = new JudgmentSeal(this, ground, c, mp, resolve);
                return true;
        }
        return false;
    }
    void ShowIcon(bool on)
    {
        if (InGameUIManager.HasInstance && InGameUIManager.Instance)
            InGameUIManager.Instance.ShowGrace(on, links ? links.graceIcon : null);
    }
    public void Reveal(string reason)
    {
        if (!GraceActive) return;
        graceLeft = 0;
        graceTicket = 0;
        LastGraceEnd = reason;
        if (visual) visual.SetGrace(false);
        ShowIcon(false);
        EnemySightCheck.ReevaluateAll();
    }
    public static void Harm(StatsManager victim)
    {
        if (Current && victim && victim.isPlayer && victim.GetComponentInParent<PlayerController>() == Current.owner)
        {
            Current.Cancel();
            Current.Reveal("damage");
        }
    }
    public static bool Hidden(Transform candidate) => Current && Current.GraceActive && candidate &&
        (candidate == Current.transform || candidate.IsChildOf(Current.transform));
    public static bool CanPerceive(EnemyController observer, Transform candidate)
        => !Hidden(candidate) || (observer && observer.SeesGrace);
    public static bool Lost(EnemyController observer) => Current && Current.GraceActive && observer &&
        !observer.SeesGrace && (!observer.sightCheck || !observer.sightCheck.target);

    public static void Remove(BibleEffectView view)
    {
        if (!view) return;
        view.gameObject.SetActive(false);
        Destroy(view.gameObject);
    }
    void LateUpdate()
    {
        if (!owner || owner.dead || !owner.isActiveAndEnabled) { Clear(); return; }
        if (room != Room) { Clear(); BindRoom(); }
        if (!rooms && World) BindRoom();
        float dt = Time.deltaTime;
        if (cues && paused != (Time.timeScale == 0))
        {
            paused = Time.timeScale == 0;
            if (paused) cues.Pause(); else cues.UnPause();
        }
        if (dt <= 0) return;
        if (GraceActive)
        {
            if (graceLeft <= dt) Reveal("expired");
            else graceLeft -= dt;
        }
        if (sanctuary && !sanctuary.Step(dt)) sanctuary = null;
        shots.Step(dt);
        if (spirit != null && !spirit.Step(dt)) spirit = null;
        if (judgment != null && !judgment.Step(dt)) judgment = null;
    }
}

internal static class BibleTargets
{
    internal static readonly ContactFilter2D All = new ContactFilter2D { useTriggers = true };
    internal static readonly int Terrain = LayerMask.GetMask("Ground", "Platform");
    internal static bool Valid(EnemyController e) => e && e.isActiveAndEnabled && e.BibleRoom == BibleRuntime.Room &&
        e.statsManager && e.statsManager.isActiveAndEnabled && e.statsManager.stats.currentHp > 0 &&
        !e.statsManager.IsInvincible && e.CanReceiveBibleHit;
    internal static EnemyController From(Collider2D c)
    {
        if (!c || !c.CompareTag("Enemy")) return null;
        var e = c.GetComponentInParent<EnemyController>();
        return Valid(e) ? e : null;
    }
    internal static Vector2 Center(EnemyController e)
    {
        var body = e.GetComponent<Collider2D>();
        return body && body.enabled ? body.bounds.center : e.transform.position;
    }
    internal static void Hit(EnemyController e, int power, Vector2 direction)
    {
        if (!Valid(e)) return;
        var s = e.statsManager;
        int damage = s.DamageCaculator(power, s.stats.def, true, false);
        s.TryEnterDamageGate(damage, direction, 0, 0, true);
    }
}
