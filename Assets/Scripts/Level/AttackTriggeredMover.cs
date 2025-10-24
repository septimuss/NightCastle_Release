using System.Collections;
using UnityEngine;

public class AttackTriggeredMover : MonoBehaviour
{
    [Header("기본 설정")]
    [SerializeField] private GameObject animationObject;
    [SerializeField] private bool melee;
    [SerializeField] private bool range;
    [SerializeField] private ObjectMover targetMover; // 연결된 ObjectMover
    [SerializeField] private bool isRepeatable = false; // 반복 가능 여부
    [SerializeField] private int triggerId; // 고유 ID (저장용)

    [Header("재트리거 제어")]
    [Tooltip("한번 히트 이후, 다시 판정 가능해지기까지의 대기시간(초)")]
    [SerializeField] private float retriggerCooldown = 1f;
    private float nextTriggerTime = 0f;

    [Header("사운드 & 이펙트")]
    [SerializeField] private string hitSoundName = "hit";
    [SerializeField] private string activateSoundName = "deviceActivate";
    [SerializeField] private string hitFxName = "Fx_Hit";
    [SerializeField] private string activateFxName = "Fx_Pentagram";

    private bool isActivated = false;
    private bool isCurrentlyAtTarget = false; // 현재 target 위치에 있는지 여부
    private Collider2D triggerCollider;
    private FXManager fxManager;

    private void Start()
    {
        // ObjectMover가 지정되지 않았다면 같은 오브젝트에서 찾기
        if (targetMover == null)
            TryGetComponent(out targetMover);

        if (triggerCollider == null)
            TryGetComponent(out triggerCollider);

        if (fxManager == null)
            TryGetComponent(out fxManager);

        // 저장된 상태 로드
        LoadActivationState();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 쿨다운 중이면 무시
        if (Time.time < nextTriggerTime) return;

        // 플레이어의 근접 공격
        if (collision.CompareTag("PlayerAttack") && melee)
            HandleAttack();

        // 플레이어 발사체
        if (range && collision.TryGetComponent<ProjectileController>(out var projectile))
        {
            if (projectile.fromPlayer && !projectile.magic)
                HandleAttack();
        }
    }

    private void HandleAttack()
    {
        // 이미 활성화(1회형)라면 무시
        if (isActivated && !isRepeatable) return;

        // 히트 직후 재트리거 잠금
        nextTriggerTime = Time.time + retriggerCooldown;

        // 히트 사운드/이펙트
        PlayHitEffect();

        if (isRepeatable)
        {
            ToggleMover();
        }
        else
        {
            ActivateMover();
            SaveActivationState();
        }
    }

    /// <summary>
    /// 반복형: 상태를 토글한다. (이동 완료까지 대기 후 콜라이더 재활성화)
    /// </summary>
    private void ToggleMover()
    {
        if (targetMover == null) return;

        // 즉시 충돌 방지(이전 로직 유지: 이동 중 중복 판정 방지에 유효)
        if (triggerCollider != null) triggerCollider.enabled = false;
        if (animationObject != null)
            animationObject.SetActive(false);

        PlayActivateEffect();

        bool toTarget = !isCurrentlyAtTarget;

        // 이동 완료 후 처리(반복형: 완료 시 콜라이더 켜기)
        StartCoroutine(WaitAndFinalizeMove(
            movingToTarget: toTarget,
            reenableColliderAfter: true,
            disableColliderAfter: false));

        if (toTarget)
        {
            targetMover.MoveToTarget();
        }
        else
        {
            targetMover.MoveToOriginal();
        }
    }

    /// <summary>
    /// 1회형: 타겟으로 이동. (이동 완료 후 콜라이더 비활성화 확정)
    /// </summary>
    private void ActivateMover()
    {
        if (targetMover == null) return;

        isActivated = true;

        PlayActivateEffect();

        // 이동 완료 후 처리(1회형: 완료 시 콜라이더 끄기(영구))
        StartCoroutine(WaitAndFinalizeMove(
            movingToTarget: true,
            reenableColliderAfter: false,
            disableColliderAfter: true));

        targetMover.MoveToTarget();
    }

    /// <summary>
    /// ObjectMover의 이동이 끝날 때까지 기다린 다음 상태/콜라이더를 마무리.
    /// </summary>
    private IEnumerator WaitAndFinalizeMove(bool movingToTarget, bool reenableColliderAfter, bool disableColliderAfter)
    {
        // 이동 중이면 완료까지 대기
        while (targetMover != null && targetMover.IsMoving())
            yield return null;

        // 상태 동기화
        isCurrentlyAtTarget = movingToTarget;

        // 반복형: 완료 후 콜라이더 켜기
        if (reenableColliderAfter)
        {
            if (triggerCollider != null)
                triggerCollider.enabled = true;
            if (animationObject != null)
                animationObject.SetActive(true);
        }


        // 1회형: 완료 후 콜라이더 끄기(영구)
        if (disableColliderAfter)
        {
            if (triggerCollider != null)
                triggerCollider.enabled = false;
            if (animationObject != null)
                animationObject.SetActive(false);
        }
    }

    private void PlayHitEffect()
    {
        if (!string.IsNullOrEmpty(hitSoundName))
            SoundManager.Instance.PlaySound3D(hitSoundName, transform);
        if (!string.IsNullOrEmpty(hitFxName))
            fxManager.PlayFX(hitFxName, transform);
    }

    private void PlayActivateEffect()
    {
        if (!string.IsNullOrEmpty(activateSoundName))
            SoundManager.Instance.PlaySound3D(activateSoundName, transform);
        if (!string.IsNullOrEmpty(activateFxName))
            fxManager.PlayFX(activateFxName, transform);
    }

    private void LoadActivationState()
    {
        // 반복형은 저장 안 함
        if (isRepeatable)
        {
            if (targetMover != null)
                isCurrentlyAtTarget = targetMover.IsMoved;
            return;
        }

        // 1회형 로드
        if (DataBase.Instance.triggeredMovers.ContainsKey(triggerId))
        {
            isActivated = DataBase.Instance.triggeredMovers[triggerId];

            if (isActivated && targetMover != null)
            {
                // 이미 활성화된 상태면 즉시 타겟 위치로 고정 및 콜라이더 비활성
                targetMover.SetToTarget();
                isCurrentlyAtTarget = true;

                if (triggerCollider != null)
                    triggerCollider.enabled = false;
                if (animationObject != null)
                    animationObject.SetActive(false);
            }
        }
    }

    private void SaveActivationState()
    {
        if (isRepeatable) return;
        DataBase.Instance.triggeredMovers[triggerId] = isActivated;
    }

    /// <summary>외부에서 강제 활성화</summary>
    public void ForceActivate()
    {
        // 강제 발동 시에도 쿨다운 갱신
        nextTriggerTime = Time.time + retriggerCooldown;

        if (isRepeatable)
        {
            ToggleMover();
        }
        else
        {
            ActivateMover();
            SaveActivationState();
        }
    }

    public void ResetActivation()
    {
        isActivated = false;
        isCurrentlyAtTarget = false;
        nextTriggerTime = 0f;

        if (triggerCollider != null) triggerCollider.enabled = true;

        if (targetMover != null) targetMover.SetToOriginal();

        if (!isRepeatable)
            DataBase.Instance.triggeredMovers[triggerId] = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (targetMover != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, targetMover.transform.position);
            Gizmos.DrawWireSphere(targetMover.transform.position, 0.5f);
        }

        if (TryGetComponent<Collider2D>(out var col))
        {
            Color gizmoColor = Color.red;

            if (isRepeatable)
                gizmoColor = isCurrentlyAtTarget ? Color.blue : Color.green;
            else if (isActivated)
                gizmoColor = Color.green;

            Gizmos.color = gizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;

            if (col is BoxCollider2D box)
                Gizmos.DrawWireCube(box.offset, box.size);
            else if (col is CircleCollider2D circle)
                Gizmos.DrawWireSphere(circle.offset, circle.radius);
        }
    }
}
