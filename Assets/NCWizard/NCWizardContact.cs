using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(AttackCollider))]
public sealed class NCWizardContact : MonoBehaviour
{
    [Header("Tick")]
    [Tooltip("바디 내부에 머무는 동안 타격 주기(초)")]
    public float tickInterval = 0.55f;

    [Header("Target Filter")]
    public string targetTag = "PlayerBody";   // 플레이어 쪽 태그

    [Header("Options")]
    public bool magic = false;                // 컨텐츠 무적(IgnoreDamage) 무시할지
    public bool hitOnEnter = true;            // 진입 즉시 1회 타격
    public bool useDamage = false;            // 공격력을 기반으로 하지 않고 고정 데미지값 사용
    public int damage = 0;                    // useDamage = true일때 데미지값. 0이면 1로 고정.

    private readonly Dictionary<StatsManager, float> _nextTickAt = new();
    private AttackCollider _attackCol;        // 같은 오브젝트의 AttackCollider (force/ownerStats 참조)
    private Collider2D _col;

    void Awake()
    {
        _col = GetComponent<Collider2D>();
        _col.isTrigger = true;

        _attackCol = GetComponent<AttackCollider>();
        if (_attackCol.ownerStats == null)
        {
            // Combat이 붙어 있다면 그쪽 StatsManager를 우선
            var combat = GetComponentInParent<Combat>();
            if (combat)
            {
                // Combat.Start에서 statsManager를 잡아두므로, 바로 접근 가능
                var sm = combat.GetComponent<StatsManager>() ?? combat.GetComponentInParent<StatsManager>();
                if (sm) _attackCol.ownerStats = sm;
            }

            // 그래도 없으면 최종 폴백: 부모 체인에서 StatsManager 검색
            if (_attackCol.ownerStats == null)
                _attackCol.ownerStats = GetComponentInParent<StatsManager>();
        }
    }

    internal void ResetContacts() => _nextTickAt.Clear();
    void OnDisable() => ResetContacts();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || !_col || !_col.enabled) return;
        if (!other || !other.CompareTag(targetTag)) return;
        var stats = other.GetComponentInParent<StatsManager>();
        if (!stats) return;
        if (hitOnEnter) TryTick(stats, force: true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other || !other.CompareTag(targetTag)) return;
        var stats = other.GetComponentInParent<StatsManager>();
        if (!stats) return;

        _nextTickAt.Remove(stats);
    }

    void FixedUpdate()
    {
        if (!_col.enabled) { ResetContacts(); return; }
        if (_nextTickAt.Count == 0) return;

        float now = Time.time;
        // 멤버 리스트 재사용: GC 없음
        if (_tmpKeys == null) _tmpKeys = new List<StatsManager>(8);
        _tmpKeys.Clear();
        _tmpKeys.AddRange(_nextTickAt.Keys);

        foreach (var stats in _tmpKeys)
        {
            if (!stats) { _nextTickAt.Remove(stats); continue; }
            if (now >= _nextTickAt[stats])
                TryTick(stats, force: true);
        }
    }

    private List<StatsManager> _tmpKeys;

    private void TryTick(StatsManager targetStats, bool force)
    {
        float now = Time.time;
        if (!force && _nextTickAt.TryGetValue(targetStats, out var t) && now < t)
            return;
        if (_attackCol == null || _attackCol.ownerStats == null)
        {
            // 소유자 정보가 없으면 타격 불가
            _nextTickAt[targetStats] = now + tickInterval;
            return;
        }

        // === 데미지/넉백 산출 ===
        int atk = 0;
        if (!useDamage)
        {
            atk = _attackCol.ownerStats.DamageCaculator(_attackCol.ownerStats.stats.atk, targetStats.stats.def, false, true);
        }
        else
        {
            atk = _attackCol.ownerStats.DamageCaculator(damage, targetStats.stats.def, false, true);
        }
            // 넉백 방향: 적 기준으로 플레이어에게 밀기(좌우)
            float dir = Mathf.Sign(targetStats.transform.position.x - transform.position.x);
        Vector2 knockDir = new Vector2(dir, 0f);

        // Force: AttackCollider에서 그대로 참조
        float forceX = _attackCol.forcePowerX;
        float forceY = _attackCol.forcePowerY;

        // === 게이트 경유 적용 ===
        if (targetStats.TryEnterDamageGate(atk, knockDir, forceX, forceY, magic, sourceToken: 0))
        {
            _nextTickAt[targetStats] = now + tickInterval;
        }
        else
        {
            // 거절 시에도 과도한 재시도 방지
            _nextTickAt[targetStats] = now + Mathf.Min(tickInterval, 0.05f);
        }
    }
}
