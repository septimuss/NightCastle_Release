// HitboxPresetSwitcher.cs
// - 프리셋(자식 오브젝트) 아래의 Collider2D 들만 enabled 토글로 켜/끄기
// - SetActive 미사용: Animator/Renderer 등에 영향 없음
// - 애니메이션 이벤트에서 HBOn/HBOff/HBOffAll 호출
// - AttackCollider.layerID(인스펙터)로 프리셋-레이어를 연결하고, IsLayerActive(layerID)로 게이트

using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class HitboxPresetSwitcher : MonoBehaviour
{
    [Header("Hierarchy")]
    [Tooltip("프리셋(자식 오브젝트들)을 담는 빈 오브젝트. 각 자식의 이름이 프리셋 이름이 됩니다.")]
    [SerializeField] private Transform presetsRoot;

    [Header("Options")]
    [Tooltip("OnEnable 시 모든 프리셋 콜라이더를 비활성화합니다.")]
    [SerializeField] private bool disableAllOnAwake = true;

    [Tooltip("토글 직후 같은 프레임의 판정 누락을 줄이기 위해 Physics2D.SyncTransforms() 호출.")]
    [SerializeField] private bool autoSyncTransforms = false;

    [Tooltip("수집 시 모든 프리셋 콜라이더를 강제로 isTrigger=true로 맞춥니다.")]
    [SerializeField] private bool enforceTriggers = false;

    [Header("Animator Layer Gate")]
    [SerializeField] private Animator animator;
    [SerializeField] private string activeLayerParam = "ActiveAttackLayer";
    [SerializeField, Range(0f, 1f)] private float minLayerWeight = 0.5f;

    // ===== 내부 캐시 =====
    // 프리셋 단위 레코드
    private class PresetRec
    {
        public string name;
        public int layerID;            // ← AttackCollider.layerID(인스펙터)에서 받아옴
        public Collider2D[] colliders; // 이 프리셋이 제어하는 콜라이더들
        public bool hasAttackColliders;   // 추가
    }

    // 프리셋 이름 -> 레코드
    private readonly Dictionary<string, PresetRec> _presets = new();
    // 현재 활성 프리셋 이름 집합
    private readonly HashSet<string> _active = new();

    // Body 전용 프리셋 이름(있으면 BodyColliderEnable로 켜/끔)
    private string bodyColliderName;

    // 고정 참조만 여기서
    void Awake()
    {
        if (!presetsRoot) presetsRoot = transform;
        if (!animator) animator = GetComponent<Animator>();
    }

    // 활성될 때마다 최신 상태로 재스캔/초기화
    void OnEnable()
    {
        BuildCache();
        if (disableAllOnAwake) HBOffAll();
    }

    void OnDisable()
    {
        // 풀 복귀/비활성화 시 안전하게 모두 끔
        HBOffAll();
        // _presets는 남겨도 되지만, 확실히 하려면 비움
        // _presets.Clear();
    }

    // ====== 프리셋 스캔/캐시 ======
    private void BuildCache()
    {
        _presets.Clear();
        _active.Clear();
        bodyColliderName = null;

        if (!presetsRoot)
        {
            Debug.LogWarning("[HitboxPresetSwitcher] presetsRoot가 비어있습니다.");
            return;
        }

        // presetsRoot의 각 '자식'이 하나의 프리셋
        for (int i = 0; i < presetsRoot.childCount; i++)
        {
            var p = presetsRoot.GetChild(i);
            string presetName = p.name;

            if (_presets.ContainsKey(presetName))
            {
                Debug.LogWarning($"[HitboxPresetSwitcher] 중복된 프리셋 이름: {presetName}");
                continue;
            }

            // 1) 우선 AttackCollider로 수집을 시도
            var attackCols = p.GetComponentsInChildren<AttackCollider>(includeInactive: true);

            int layerID = 0; // 기본값: AttackCollider가 없으면 0으로 간주
            var cList = new List<Collider2D>(8);
            bool hasAC = attackCols != null && attackCols.Length > 0;
            if (hasAC)
            {
                layerID = attackCols[0].layerID;
                if (attackCols[0].isBodyCollider) bodyColliderName = presetName;

                foreach (var ac in attackCols)
                {
                    if (ac && ac.TryGetComponent(out Collider2D c2d))
                    {
                        if (enforceTriggers) c2d.isTrigger = true;
                        cList.Add(c2d);
                    }
                }
            }
            else
            {
                // ★ AttackCollider가 없으면: 자식의 모든 Collider2D를 제어 + layerID=0 고정
                var cols = p.GetComponentsInChildren<Collider2D>(true);
                foreach (var c2d in cols)
                {
                    if (!c2d) continue;
                    if (enforceTriggers) c2d.isTrigger = true;
                    cList.Add(c2d);
                }
            }

            if (cList.Count == 0) continue;

            _presets[presetName] = new PresetRec
            {
                name = presetName,
                layerID = layerID,
                colliders = cList.ToArray(),
                hasAttackColliders = hasAC    // ★ 저장
            };
        }
    }


    // ====== 게이트: 해당 레이어가 현재 유효한가? ======
    private bool IsLayerActive(int layerIndex)
    {
        if (!animator) return true; // 애니메이터가 없으면 게이트 패스(옵션)

        if (layerIndex < 0 || layerIndex >= animator.layerCount) return false;
        if (animator.GetLayerWeight(layerIndex) < minLayerWeight) return false;

        // 현재 활성 공격 레이어 파라미터와 일치할 때만 허용
        int active = animator.GetInteger(activeLayerParam);
        if (active != layerIndex) return false;

        return true;
    }

    // ====== 공개 API (애니메이션 이벤트에서 호출) ======

    /// <summary>보디 콜라이더를 켜거나 끕니다.</summary>
    public void BodyColliderEnable(bool enable)
    {
        if (string.IsNullOrEmpty(bodyColliderName)) return;
        if (_presets.TryGetValue(bodyColliderName, out var rec))
        {
            SetEnabled(rec.colliders, enable);
            if (enable) _active.Add(bodyColliderName);
            else _active.Remove(bodyColliderName);
            if (autoSyncTransforms) Physics2D.SyncTransforms();
        }
    }

    /// <summary>프리셋 이름으로 해당 프리셋의 콜라이더를 전부 켭니다.</summary>
    public void HBOn(string presetName)
    {
        if (string.IsNullOrEmpty(presetName)) return;
        if (!_presets.TryGetValue(presetName, out var rec))
        {
            Debug.LogWarning($"[HitboxPresetSwitcher] 프리셋 '{presetName}' 없음");
            return;
        }
        // AttackCollider가 없던 프리셋이면 ActiveAttackLayer를 0으로 강제
        if (!rec.hasAttackColliders && animator && !string.IsNullOrEmpty(activeLayerParam) && HasIntParam(animator, activeLayerParam))
        {
            animator.SetInteger(activeLayerParam, 0);
        }
        // 1) 레이어 게이트: 현재 레이어가 유효하지 않으면 무시 → 중복 활성 방지 핵심
        if (!IsLayerActive(rec.layerID)) return;

        // 2) 이미 ON이면 무시(아이도포턴스)
        if (_active.Contains(presetName)) return;

        SetEnabled(rec.colliders, true);
        _active.Add(presetName);

        if (autoSyncTransforms) Physics2D.SyncTransforms();
    }

    /// <summary>프리셋 이름으로 해당 프리셋의 콜라이더를 전부 끕니다.</summary>
    public void HBOff(string presetName)
    {
        if (string.IsNullOrEmpty(presetName)) return;
        if (!_presets.TryGetValue(presetName, out var rec))
            return;

        // 이미 OFF면 무시
        if (!_active.Contains(presetName)) return;

        SetEnabled(rec.colliders, false);
        _active.Remove(presetName);

        if (autoSyncTransforms) Physics2D.SyncTransforms();
    }

    /// <summary>모든 프리셋 콜라이더를 끕니다.</summary>
    public void HBOffAll()
    {
        foreach (var kv in _presets)
            SetEnabled(kv.Value.colliders, false);

        _active.Clear();

        if (autoSyncTransforms) Physics2D.SyncTransforms();
    }
    private static bool HasIntParam(Animator anim, string name)
    {
        int hash = Animator.StringToHash(name);
        foreach (var p in anim.parameters)
            if (p.type == AnimatorControllerParameterType.Int && p.nameHash == hash)
                return true;
        return false;
    }
    // ====== 유틸 ======
    private static void SetEnabled(Collider2D[] cols, bool value)
    {
        if (cols == null) return;
        for (int i = 0; i < cols.Length; i++)
        {
            var c = cols[i];
            if (!c) continue;
            c.enabled = value;
        }
    }

    // 디버그용: 현재 활성 프리셋 이름들
    public IReadOnlyCollection<string> ActivePresetNames => _active;

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (_presets == null || _presets.Count == 0) return;
        foreach (var name in _active)
        {
            if (!_presets.TryGetValue(name, out var rec)) continue;
            foreach (var c in rec.colliders)
            {
                if (!c) continue;
                var b = c.bounds;
                UnityEditor.Handles.Label(b.center + Vector3.up * 0.1f, $"[{name}] (L{rec.layerID})");
            }
        }
    }
#endif
}
