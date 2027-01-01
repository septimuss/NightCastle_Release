using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerGroundCheck : MonoBehaviour
{

    [SerializeField] private Vector2 boxSize;
    [SerializeField] private float castDistance;
    [SerializeField] private float slopeDistance;
    [SerializeField] private float slopeXoffset;
    [SerializeField] private float slopeYoffset;
    [SerializeField] private float upwardIgnoreVy = 0.01f; // 점프 상승 판단 임계값

    [Header("Adaptive BoxCast (only while platform moves)")]
    [SerializeField] private bool useAdaptiveBox = true;   // 끄면 기존과 동일
    [SerializeField] private float vyThreshold = 0.01f;    // 이보다 |Vy|가 크면 '무빙'
    [SerializeField] private Vector2 boxSizeBoostMax = new Vector2(0.02f, 0.15f); // 가로/세로 최대 추가
    [SerializeField] private float vyToBoxScale = 0.10f;   // |Vy| -> 0~1 스케일 (클램프)
    [SerializeField] private float castBoostMax = 0.05f;   // 캐스트 거리 최대 추가
    [SerializeField] private float vyToCastScale = 0.05f;  // |Vy| -> 캐스트 보정
    public bool grounded;
    public bool isSlope;

    private Rigidbody2D ridBody;
    private float angle;
    [HideInInspector] public Vector2 per;
    private LayerMask mask;
    [Header("Platform ref (auto-bound at runtime)")]
    [SerializeField] public PlatformRef2D platformRef = new PlatformRef2D();

    private readonly HashSet<Collider2D> dropThroughIgnoredColliders = new HashSet<Collider2D>();
    private readonly RaycastHit2D[] boxCastBuffer = new RaycastHit2D[8];

    public void AddDropThroughIgnoredCollider(Collider2D col)
    {
        if (col != null) dropThroughIgnoredColliders.Add(col);
    }

    public void RemoveDropThroughIgnoredCollider(Collider2D col)
    {
        if (!ReferenceEquals(col, null)) dropThroughIgnoredColliders.Remove(col);
    }

    public void ClearDropThroughIgnoredColliders()
    {
        dropThroughIgnoredColliders.Clear();
    }

    private RaycastHit2D BoxCastIgnoringDropThrough(
        Vector2 origin,
        Vector2 size,
        float angle,
        Vector2 direction,
        float distance,
        LayerMask layerMask)
    {
        if (dropThroughIgnoredColliders.Count == 0)
        {
            return Physics2D.BoxCast(origin, size, angle, direction, distance, layerMask);
        }

        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = layerMask,
            useTriggers = Physics2D.queriesHitTriggers
        };

        int hitCount = Physics2D.BoxCast(origin, size, angle, direction, filter, boxCastBuffer, distance);
        RaycastHit2D bestHit = default;
        bool found = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D candidate = boxCastBuffer[i];
            if (candidate.collider == null || dropThroughIgnoredColliders.Contains(candidate.collider))
            {
                continue;
            }

            if (!found || candidate.distance < bestHit.distance)
            {
                bestHit = candidate;
                found = true;
            }
        }

        return bestHit;
    }

    private void Awake()
    {
        if (TryGetComponent(out Rigidbody2D _ridBody))
        {
            ridBody = _ridBody;
        }
        if (platformRef == null) platformRef = new PlatformRef2D();
    }

    public void GroundChecking()
    {
        mask = LayerMask.GetMask("Ground");
        // 1) '점프 중' + '상승 중'일 때만 접지 판정 금지
        //    - grounded == false : 이미 공중(점프) 상태
        //    - Vy > upwardIgnoreVy : 상승 중
        // 2) 플랫폼 탑승으로 y가 변해도 grounded == true 이면 통과(체크 수행)
        if (!grounded && ridBody != null && ridBody.linearVelocity.y > upwardIgnoreVy && !isSlope)
        {
            grounded = false;                // 확실히 공중으로 유지
            if (platformRef != null)
                platformRef.Clear();         // 떠난 플랫폼 영향 차단(Adaptive 박스 끔)
            return;                          // 접지 판정 스킵 (하강 시작 전까지)
        }
        // --- A) 1차 프로브: 기본 박스로 '무엇이 발 밑에 있는지'부터 확인 ---
        Vector2 baseBox = boxSize;
        float baseCast = castDistance;

        RaycastHit2D probeHit = BoxCastIgnoringDropThrough(
            transform.position, baseBox, 0f, -transform.up, baseCast, mask);

        bool platformUnderNow = (probeHit.collider != null) && probeHit.collider.CompareTag("Platform");
        // 플랫폼이면 바인딩, 아니면 즉시 해제(이게 중요: 떠난 직후 잔존 참조 제거)
        if (platformUnderNow)
            platformRef.BindFromCollider(probeHit.collider);
        else
            platformRef.Clear(); // ← 떠난 플랫폼의 Vy가 더 이상 영향을 주지 않도록
                                 // --- B) Adaptive 보정은 "지금 실제 플랫폼 위"일 때만 계산 ---
        Vector2 dynBoxSize = baseBox;
        float dynCast = baseCast;

        if (useAdaptiveBox && platformUnderNow)
        {
            float platVy = Mathf.Abs(platformRef.GetVy()); // 플랫폼 실제 Vy
            bool moving = platVy > vyThreshold;

            if (moving)
            {
                float s = Mathf.Clamp01(platVy * vyToBoxScale);
                dynBoxSize += boxSizeBoostMax * s;

                float dAdd = Mathf.Min(castBoostMax, platVy * vyToCastScale);
                dynCast += dAdd;
            }
        }

        // --- C) 2차(최종) 캐스트: 보정된 값으로 실제 판정 ---
        RaycastHit2D hit = BoxCastIgnoringDropThrough(
            transform.position, dynBoxSize, 0f, -transform.up, dynCast, mask);

        if (hit.collider != null)
        {
            if (hit.collider.CompareTag("Ground"))
            {
                grounded = true;
                platformRef.Clear();  // Ground 위면 플랫폼 참조는 필요 없음
                return;
            }
            else if (hit.collider.CompareTag("Platform"))
            {
                float platVyLocal = platformRef.GetVy();
                float relVy = ridBody.linearVelocity.y - platVyLocal;

                bool movingNow = Mathf.Abs(platVyLocal) > vyThreshold;
                float snapMax = movingNow ? 0.05f : 0.03f;
                float velEps = movingNow ? 0.12f : 0.10f;

                bool surfaceOk = hit.normal.y >= 0.8f;
                bool snapContact = (hit.distance <= snapMax) && surfaceOk;
                bool velOk = (relVy <= velEps);

                grounded = (snapContact || velOk);
                // 플랫폼 위를 떠났다면 다음 프레임에 잔존 참조가 남지 않도록 해제
                if (!grounded) platformRef.Clear();
            }
            else
            {
                platformRef.Clear();
                grounded = false;
            }
        }
        else
        {
            platformRef.Clear();
            grounded = false;
        }
    }

    public void Slope()
    {
        // 좌우 Raycast 포지션 계산
        Vector2 rightRayPosition = new Vector2(transform.position.x + slopeXoffset, transform.position.y + slopeYoffset);
        Vector2 leftRayPosition = new Vector2(transform.position.x - slopeXoffset, transform.position.y + slopeYoffset);

        // 좌우 Raycast 실행
        RaycastHit2D rightHit = Physics2D.Raycast(rightRayPosition, Vector2.down, slopeDistance, mask);
        RaycastHit2D leftHit = Physics2D.Raycast(leftRayPosition, Vector2.down, slopeDistance, mask);

        // 우측 경사면 체크
        bool isRightSlope = CheckSlopeFromHit(rightHit);
        // 좌측 경사면 체크
        bool isLeftSlope = CheckSlopeFromHit(leftHit);
        // 최종 경사면 상태 결정
        isSlope = isRightSlope || isLeftSlope;

        // 디버그 라인 그리기
        DrawSlopeDebugLines(rightRayPosition, leftRayPosition);
    }

    private bool CheckSlopeFromHit(RaycastHit2D hit)
    {
        if (hit.collider == null)
            return false;

        angle = Vector2.Angle(hit.normal, Vector2.up);

        // 각도가 0이 아닐 때만 per 업데이트 (수직/수평 제외)
        if (angle != 0)
        {
            per = Vector2.Perpendicular(hit.normal).normalized;
        }

        // 디버그 라인: 법선벡터(파란색), 수직벡터(빨간색)
        Debug.DrawLine(hit.point, hit.point + hit.normal, Color.blue);
        Debug.DrawLine(hit.point, hit.point + per, Color.red);

        return angle != 0;
    }

    private void DrawSlopeDebugLines(Vector2 rightRayPos, Vector2 leftRayPos)
    {
        // slopeDistance를 반영한 Raycast 디버그 라인 (초록색)
        Debug.DrawLine(rightRayPos, rightRayPos + Vector2.down * slopeDistance, Color.green);
        Debug.DrawLine(leftRayPos, leftRayPos + Vector2.down * slopeDistance, Color.green);
    }
    private void OnDrawGizmos()
    {
        Vector2 dynBox = boxSize;
        float dynCast = castDistance;

        // 에디터 중 Null 대비
        if (platformRef != null && platformRef.HasAny)
        {
            float vy = Mathf.Abs(platformRef.GetVy());
            if (useAdaptiveBox && vy > vyThreshold)
            {
                float s = Mathf.Clamp01(vy * vyToBoxScale);
                dynBox += boxSizeBoostMax * s;
                float dAdd = Mathf.Min(castBoostMax, vy * vyToCastScale);
                dynCast += dAdd;
            }
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position - transform.up * dynCast, dynBox);
    }
}