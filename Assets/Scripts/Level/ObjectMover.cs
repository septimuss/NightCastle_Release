using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ObjectMover : MonoBehaviour
{
    public enum SpaceMode { OffsetFromStart, AbsolutePositions }

    [Header("Position Mode")]
    [SerializeField] private SpaceMode positionMode = SpaceMode.OffsetFromStart;
    [SerializeField] private Vector3 targetOffset = Vector3.zero;
    [SerializeField] private Vector3 originalPositionAbsolute;
    [SerializeField] private Vector3 targetPositionAbsolute;

    [Header("Motion")]
    [SerializeField, Min(0f)] private float moveDuration = 0.4f;
    [SerializeField] private AnimationCurve easing = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] private bool useUnscaledTime = false;

    [Header("New Options")]
    [Tooltip("StopMovement 호출 후 같은 목적지로 재호출 시, 멈춘 진행률에서 남은 시간만큼 이어서 이동합니다.")]
    [SerializeField] private bool resumeAfterStop = true;

    [Tooltip("목표 도착 시 원점과 목표를 계속 왕복합니다(Ping-Pong).")]
    [SerializeField] private bool loopPingPong = false;

    private Coroutine movementCoroutine;
    private Vector3 originalPositionCaptured;
    private bool isMoved;

    // 재개 관련 상태
    private bool hadPartialProgress;
    private float lastProgressT;            // 0..1
    private bool lastGoalToTarget;          // 마지막 목표가 타겟이었는가
    private float lastLegDuration;          // 마지막 구간의 총 소요 시간(중간에 바뀔 수 있어 저장)

    public bool IsMoved => isMoved;
    public bool IsMoving() => movementCoroutine != null;

    public Vector3 OriginalPosition =>
        (positionMode == SpaceMode.OffsetFromStart) ? originalPositionCaptured : originalPositionAbsolute;

    public Vector3 TargetPosition =>
        (positionMode == SpaceMode.OffsetFromStart) ? (originalPositionCaptured + targetOffset) : targetPositionAbsolute;

    private void Awake()
    {
        originalPositionCaptured = transform.position;

        if (positionMode == SpaceMode.AbsolutePositions && originalPositionAbsolute == Vector3.zero && targetPositionAbsolute == Vector3.zero)
        {
            originalPositionAbsolute = transform.position;
            targetPositionAbsolute = transform.position;
        }
    }

    // ---- Required API (유지) ----
    public void MoveToTarget() => ForceMoveToTarget();
    public void MoveToOriginal() => ForceMoveToOriginal();

    public void SetToTarget()
    {
        StopMovement();
        transform.position = TargetPosition;
        isMoved = true;
        ClearPartial();
    }

    public void SetToOriginal()
    {
        StopMovement();
        transform.position = OriginalPosition;
        isMoved = false;
        ClearPartial();
    }

    public void StopMovement()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }
        // 현재 위치를 유지하고, 재개 옵션이 켜져 있으면 진행률을 남겨둠
        if (!resumeAfterStop) ClearPartial();
    }

    // ---- Force move (항상 강제 이동) ----
    public void ForceMoveToTarget()
    {
        StartLeg(/*toTarget*/ true);
    }

    public void ForceMoveToOriginal()
    {
        StartLeg(/*toTarget*/ false);
    }

    // ---- 내부 구현 ----
    private void StartLeg(bool toTarget)
    {
        Vector3 from = transform.position;
        Vector3 to = toTarget ? TargetPosition : OriginalPosition;

        float durationForThisLeg = moveDuration;

        // 같은 목표로 “멈춘 뒤 재개”하는 경우 남은 시간만 사용
        if (resumeAfterStop && hadPartialProgress && lastGoalToTarget == toTarget && lastLegDuration > 0f)
        {
            float remaining = Mathf.Clamp01(1f - lastProgressT);
            durationForThisLeg = Mathf.Max(0f, lastLegDuration * remaining);
        }
        else
        {
            // 새 다리 시작이므로 이전 부분 진행은 초기화
            ClearPartial();
        }

        if (movementCoroutine != null) StopCoroutine(movementCoroutine);
        movementCoroutine = StartCoroutine(MoveRoutine(from, to, toTarget, durationForThisLeg));
    }

    private IEnumerator MoveRoutine(Vector3 from, Vector3 to, bool movingToTarget, float durationThisLeg)
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0f, durationThisLeg);

        lastGoalToTarget = movingToTarget;
        lastLegDuration = (dur > 0f) ? dur : moveDuration; // 0이면 즉시이동이므로 기준을 moveDuration로 남겨둠

        if (dur <= 0f)
        {
            transform.position = to;
            isMoved = movingToTarget;
            movementCoroutine = null;

            // 루프 처리
            if (loopPingPong)
            {
                // 다음 구간으로 즉시 전환
                StartLeg(!movingToTarget);
            }
            yield break;
        }

        while (elapsed < dur)
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / dur);
            lastProgressT = t;
            hadPartialProgress = true;

            float eased = (easing != null) ? easing.Evaluate(t) : t;
            transform.position = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }

        transform.position = to;
        isMoved = movingToTarget;

        // 한 구간 종료: 다음 동작 결정
        movementCoroutine = null;

        if (loopPingPong)
        {
            // 루프에서는 진행률 초기화 후 반대편으로 즉시 새 다리를 시작
            ClearPartial();
            StartLeg(!movingToTarget);
        }
        else
        {
            // 루프가 아니면 마지막 상태만 유지, 재개 옵션을 위해 완료 진행률 기록(=1)
            lastProgressT = 1f;
            hadPartialProgress = true;
            lastGoalToTarget = movingToTarget;
        }
    }

    private void ClearPartial()
    {
        hadPartialProgress = false;
        lastProgressT = 0f;
        lastLegDuration = 0f;
    }

    // ---- 설정자 ----
    public void SetMoveSettings(float duration, AnimationCurve curve = null, bool? unscaled = null)
    {
        moveDuration = duration;
        if (curve != null) easing = curve;
        if (unscaled.HasValue) useUnscaledTime = unscaled.Value;
    }

    public void SetResumeAfterStop(bool enable) => resumeAfterStop = enable;
    public void SetLoop(bool enable)
    {
        loopPingPong = enable;

        // 루프를 켰는데 현재 이동 중이 아니고 양 끝점에 있다면 루프를 시작하려면 한 번 호출 필요
        // (자동 시작은 사용자 의도를 벗어날 수 있어 여기서는 하지 않음)
    }

    public void SetTargetOffset(Vector3 offset) => targetOffset = offset;
    public void SetAbsolutePositions(Vector3 originalAbs, Vector3 targetAbs)
    {
        originalPositionAbsolute = originalAbs;
        targetPositionAbsolute = targetAbs;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 orig = (Application.isPlaying)
            ? ((positionMode == SpaceMode.OffsetFromStart) ? originalPositionCaptured : originalPositionAbsolute)
            : ((positionMode == SpaceMode.OffsetFromStart) ? transform.position : originalPositionAbsolute);

        Vector3 tgt = (positionMode == SpaceMode.OffsetFromStart)
            ? orig + targetOffset
            : targetPositionAbsolute;

        Gizmos.DrawLine(orig, tgt);
        Gizmos.color = Color.green; Gizmos.DrawWireSphere(orig, 0.05f);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(tgt, 0.05f);
    }
#endif
}
