using System.Collections.Generic;
using UnityEngine;

public class EnemySightCheck : MonoBehaviour
{
    public Collider2D target;
    [SerializeField] public bool npcPriority;
    [SerializeField] private bool ignoreGround;
    public bool targetable;
    public bool statue, trap;
    private EnemyController observer;
    private Collider2D observedEnemy;
    private ContactFilter2D filter;
    private readonly HashSet<Collider2D> candidates = new();
    private readonly List<RaycastHit2D> hits = new(8);
    private static readonly HashSet<EnemySightCheck> active = new();

    private void Awake()
    {
        observer = GetComponentInParent<EnemyController>();
        filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(ignoreGround ? LayerMask.GetMask("Player","Npc") :
            LayerMask.GetMask("Ground","Player","Npc"));
        if (GetComponentInParent<Laser>()) statue = true;
    }
    private void Start()
    {
        if (statue || !observer) return;
        if (observer.animator && observer.animator.runtimeAnimatorController &&
            observer.animator.GetBehaviour<TrapLaser>()) observer.isBibleTrap = true;
        if (trap) observer.isBibleTrap = true;
    }
    private void OnEnable() => active.Add(this);
    private void OnDisable()
    {
        active.Remove(this);
        candidates.Clear();
        observedEnemy = target = null;
        targetable = false;
    }
    private void FixedUpdate() => Reevaluate();
    public static void ReevaluateAll()
    {
        foreach (var sensor in active) if (sensor) sensor.Reevaluate();
    }
    private bool Visible(Collider2D c)
    {
        if (!c || !c.enabled || !c.gameObject.activeInHierarchy) return false;
        if (npcPriority && c.CompareTag("Npc")) return true;
        if (!c.CompareTag("PlayerBody")) return false;
        if (statue) return !BibleRuntime.Hidden(c.transform);
        return trap || BibleRuntime.CanPerceive(observer,c.transform);
    }
    private Collider2D SightCheck(Collider2D candidate)
    {
        hits.Clear();
        Physics2D.Linecast(transform.position,candidate.bounds.center,filter,hits);
        foreach (var hit in hits)
        {
            var c = hit.collider;
            if (!c) continue;
            if (!ignoreGround && (c.gameObject.layer == LayerMask.NameToLayer("Ground") || c.CompareTag("Ground"))) break;
            if (Visible(c) && candidates.Contains(c)) return c;
        }
        return null;
    }
    private static readonly System.Predicate<Collider2D> invalidCandidate = Invalid;
    private static bool Invalid(Collider2D body) => !body || !body.enabled || !body.gameObject.activeInHierarchy;
    public void Reevaluate()
    {
        if (candidates.Count > 0) candidates.RemoveWhere(invalidCandidate);
        bool wasPlayer = target && target.CompareTag("PlayerBody");
        float closest = float.PositiveInfinity;
        bool npc = false;
        observedEnemy = null;
        foreach (var c in candidates)
        {
            if (!Visible(c)) continue;
            var seen = SightCheck(c);
            if (!seen) continue;
            bool preferred = npcPriority && seen.CompareTag("Npc");
            float distance = (seen.bounds.center-transform.position).sqrMagnitude;
            if (npc && !preferred || npc == preferred && distance >= closest) continue;
            observedEnemy = seen;
            npc = preferred;
            closest = distance;
        }
        target = observedEnemy;
        targetable = target != null;
        if (wasPlayer && !targetable && BibleRuntime.Lost(observer) && observer.animator)
        {
            foreach (var param in observer.animator.parameters)
                if (param.type == AnimatorControllerParameterType.Bool && param.name == "tracking")
                    observer.animator.SetBool(param.nameHash,false);
        }
    }
    private void Track(Collider2D c)
    {
        if (c.CompareTag("PlayerBody") || c.CompareTag("Npc"))
            if (candidates.Add(c) && Visible(c)) Reevaluate();
    }
    private void OnTriggerEnter2D(Collider2D c) => Track(c);
    private void OnTriggerStay2D(Collider2D c) => Track(c);
    private void OnTriggerExit2D(Collider2D c)
    {
        if (candidates.Remove(c)) Reevaluate();
    }
}
