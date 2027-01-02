using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NCWizard : MonoBehaviour
{
    [SerializeField, Range(0,3)] int variant;
    [SerializeField] Texture2D bodySheet, spellSheet, warpOut, warpIn;
    static readonly HashSet<NCWizard> reservations = new HashSet<NCWizard>();
    EnemyController owner;
    EnemySightCheck sensor;
    HitboxPresetSwitcher switcher;
    EnemyCombat combat;
    SpriteRenderer bodyView, from, to;
    SoundController sound;
    NCWizardGround ground;
    NCWizardArt art;
    Vector2 origin, destination;
    Collider2D locked;
    bool warping, moved, wasIgnoring, hadContact;
    Collider2D contact;
    NCWizardContact touch;
    float start, recoveryUntil;
    int frame;
    string lastWarp = "시도 전";
    NCWizardGround.Block blocked;
    Sprite beforeWarp;
    sealed class Warning
    {
        internal SpriteRenderer view;
        internal Vector2 first, point;
        internal Collider2D target;
        internal bool busy, reverse, follow;
        internal float born;
        internal int room;
        internal void Clear()
        {
            busy = follow = reverse = false;
            target = null;
            if (view) { view.enabled = false; view.sprite = null; view.flipX = false; }
        }
    }
    readonly List<Warning> warnings = new List<Warning>(2);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetReservations() => reservations.Clear();

    void Awake()
    {
        owner = GetComponentInParent<EnemyController>();
        sensor = GetComponentInChildren<EnemySightCheck>(true);
        switcher = GetComponent<HitboxPresetSwitcher>();
        sound = GetComponent<SoundController>();
        bodyView = GetComponent<SpriteRenderer>();
        combat = GetComponent<EnemyCombat>();
        touch = GetComponentInChildren<NCWizardContact>(true);
        if (touch) contact = touch.GetComponent<Collider2D>();
        ground = new NCWizardGround(owner, sensor);
    }

    NCWizardArt Art => art ?? (art = NCWizardArt.Get(bodySheet,spellSheet,warpOut,warpIn,variant));
    public string Inspection
    {
        get
        {
            var state = GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            string pose = warping ? "이동 F"+frame+" → "+destination :
                state.IsName("enemy_18_cast") ? "시전" : state.IsName("enemy_18_attack") ? "공격" :
                state.IsName("enemy_18_damaged") ? "피격" : "진입·대기";
            if (Time.time < recoveryUntil) pose += $" / 공격 후 대기 {recoveryUntil-Time.time:F2}초";
            var t = sensor.target;
            Vector2 gap = t ? (Vector2)t.transform.position - owner.body.position : default;
            string distance = t ? $" / ΔX {Mathf.Abs(gap.x):F2} ΔY {Mathf.Abs(gap.y):F2}" : "";
            return "형 "+new[]{"기본","A","B","C"}[variant]+" / "+pose+" / 시야 "+
                (sensor.target ? sensor.target.name : "-")+" / 표식 "+warnings.FindAll(w => w.busy).Count +
                distance + " / 최근 순간이동 " + lastWarp +
                (blocked == NCWizardGround.Block.없음 ? "" : " (" + blocked + ")");
        }
    }
    bool Live => owner && owner.isActiveAndEnabled && owner.activeSprite == gameObject &&
        owner.statsManager && owner.statsManager.stats.currentHp > 0;

    SpriteRenderer Effect(string label)
    {
        var go = new GameObject(label);
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        if (NCWizardArt.Unlit) sr.sharedMaterial = NCWizardArt.Unlit;
        sr.sortingLayerID = -1680340919; // same layer as Fx_BloodMagic
        sr.sortingOrder = 0;
        sr.enabled = false;
        return sr;
    }

    void Draw(SpriteRenderer view, Sprite image, Vector2 pos, bool reverse = false)
    {
        view.transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        view.flipX = (transform.lossyScale.x < 0f) != reverse;
        view.sprite = image;
        view.enabled = true;
    }

    internal bool Reserved(Vector2 feet)
    {
        foreach (var w in reservations)
            if (w && w != this && Mathf.Abs(w.destination.x-feet.x) < .9f &&
                Mathf.Abs(w.destination.y-feet.y) < 1.25f) return true;
        return false;
    }

    Collider2D Target()
    {
        var t = sensor.target;
        return t && t.enabled && t.gameObject.activeInHierarchy && t.CompareTag("PlayerBody") &&
            owner.Attackable(t.transform) ? t : null;
    }

    // The attack and idle behaviours are separate. Keep the deadline on this instance.
    internal void BeginRecovery(float seconds)
    {
        if (Live) recoveryUntil = Time.time + Mathf.Max(0f, seconds);
    }

    internal string Decide()
    {
        if (!Live || Time.time < recoveryUntil) return null;
        owner.groundCheck.GroundChecking();
        var t = Target();
        if (!owner.groundCheck.grounded || !t) return null;
        owner.TrackingTarget(t.transform);
        return owner.DistanceCheck(t.transform, 3f) ? "dash" : "cast";
    }

    internal void StartWarp()
    {
        EndWarp();
        if (!Live) return;
        owner.groundCheck.GroundChecking();
        blocked = NCWizardGround.Block.없음;
        if (!owner.groundCheck.grounded) { lastWarp = "미접지"; return; }
        locked = Target();
        if (!locked || !owner.DistanceCheck(locked.transform,2f))
        {
            lastWarp = "근접 조건 해제";
            locked = null;
            return;
        }
        if (!ground.Find(locked,this,out destination))
        {
            lastWarp = "착지 후보 없음";
            blocked = ground.Rejected;
            locked = null;
            return;
        }
        lastWarp = "예고 중";
        if (!from) from = Effect("Wizard source");
        if (!to) to = Effect("Wizard destination");
        _ = Art;
        origin = owner.body.position;
        beforeWarp = bodyView.sprite;
        reservations.Add(this);
        wasIgnoring = owner.statsManager.IgnoreHit;
        hadContact = contact && contact.enabled;
        warping = true;
        start = Time.time;
        moved = false;
        frame = 0;
        owner.body.linearVelocity = Vector2.zero;
        owner.statsManager.IgnoreHitSwitch(true);
        if (touch) touch.ResetContacts();
        switcher.BodyColliderEnable(false);
        if (sound) sound.PlaySFX("wizard_dash");
    }

    string Continue()
    {
        EndWarp();
        if (!Live) return "idle";
        sensor.Reevaluate();
        var target = Target();
        if (!target) return "idle";
        owner.TrackingTarget(target.transform);
        return "cast";
    }

    internal string Tick()
    {
        if (!warping || !Live) return Continue();
        frame = Mathf.FloorToInt((Time.time-start)*60f+.0001f);
        if (!moved && frame>=18)
        {
            sensor.Reevaluate();
            if (!locked || sensor.target != locked)
            {
                lastWarp = "대상 이탈";
                return Continue();
            }
            if (!ground.Allowed(destination,locked,this))
            {
                lastWarp = "착지 재검사 취소";
                blocked = ground.Rejected;
                return Continue();
            }
            lastWarp = "이동 완료";
            owner.body.linearVelocity = Vector2.zero;
            owner.body.position = destination;
            moved = true;
            owner.TrackingTarget(locked.transform);
        }
        if (frame >= 30) return Continue();
        return null;
    }

    internal void EndWarp()
    {
        reservations.Remove(this);
        locked = null;
        if (!warping) return;
        if (lastWarp == "예고 중") lastWarp = "동작 중단";
        warping = moved = false;
        if (from) from.enabled = false;
        if (to) to.enabled = false;
        if (bodyView) bodyView.sprite = beforeWarp;
        if (owner && owner.statsManager && !wasIgnoring) owner.statsManager.IgnoreHitSwitch(false);
        if (switcher && switcher.isActiveAndEnabled && hadContact) switcher.BodyColliderEnable(true);
        if (owner && owner.body) owner.body.linearVelocity = Vector2.zero;
    }

    internal bool Attack()
    {
        if (!Live) return false;
        var t = Target();
        if (!t || !ground.Clear(owner.body.position,t.bounds.center)) return false;
        Warning w = null;
        foreach (var candidate in warnings)
            if (!candidate.busy) { w = candidate; break; }
        if (w == null)
        {
            w = new Warning { view = Effect("Wizard warning") };
            warnings.Add(w);
        }
        w.busy = true;
        w.target = t;
        w.room = BibleRuntime.Room;
        w.born = Time.time;
        Vector2 feet = t.transform.position;
        w.first = w.point = feet + Vector2.up * .5f;
        w.follow = variant == 3;
        w.reverse = false;
        if (variant == 1 && t.attachedRigidbody)
        {
            float vx = t.attachedRigidbody.linearVelocity.x;
            var ahead = w.first + Vector2.right * Mathf.Sign(vx);
            if (Mathf.Abs(vx) > .05f && ground.CanAim(ahead))
            {
                w.point = ahead;
                w.reverse = vx < 0;
            }
        }
        else if (variant == 2 && ground.Below(feet,out var floor)) w.point = floor;
        Draw(w.view,Art.spell[0],w.point,w.reverse);
        return true;
    }

    void UpdateWarning(Warning w)
    {
        if (!Live || w.room != BibleRuntime.Room) { w.Clear(); return; }
        int f = Mathf.FloorToInt((Time.time-w.born)*60f+.0001f);
        if (w.follow)
        {
            if (f >= 60 || !w.target || sensor.target != w.target ||
                !w.target.enabled || !BibleRuntime.CanPerceive(owner,w.target.transform)) w.follow = false;
            else
            {
                Vector2 p = w.first;
                p.x += Mathf.Clamp(w.target.transform.position.x-p.x,-1.5f,1.5f);
                if (ground.CanAim(p)) w.point = p;
            }
        }
        if (f < 120) { Draw(w.view,Art.spell[Mathf.Max(0,f)],w.point,w.reverse); return; }
        Vector2 point = w.point;
        var unlit = w.view.sharedMaterial;
        bool flip = w.reverse;
        w.Clear();
        // Pass no pre-FX: the 120-frame warning above is the sole source of delay.
        combat.SinglePositionAttack(0,"Projectile_BloodMagic",0,point,null,null,shot =>
        {
            var fx = shot.GetComponent<NCWizardBurst>();
            if (!fx) fx = shot.gameObject.AddComponent<NCWizardBurst>();
            fx.Bind(Art,unlit,flip);
        });
    }

    void LateUpdate()
    {
        if (warping)
        {
            int f = Mathf.Clamp(frame,0,29);
            bodyView.sprite = Art.fade[f];
            Draw(from,Art.from[f],origin);
            Draw(to,Art.to[f],destination);
        }
        for (int i=0;i<warnings.Count;++i)
            if (warnings[i].busy) UpdateWarning(warnings[i]);
    }
    void OnDisable()
    {
        recoveryUntil = 0f;
        EndWarp();
        lastWarp = "시도 전";
        blocked = NCWizardGround.Block.없음;
        foreach (var w in warnings) w.Clear();
    }
}
