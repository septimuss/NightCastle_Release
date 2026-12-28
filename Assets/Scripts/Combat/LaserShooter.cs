using System.Collections;
using UnityEngine;

public class LaserShooter : MonoBehaviour
{
    [Header("레이저 설정")]
    [SerializeField] public bool magic;
    [SerializeField] private int damage;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private bool liveUpdateDuringLaser = true; // 레이저 켜진 동안 Ground/타겟 변화에 실시간 반응
    [SerializeField] public bool useTargetTransform = false; // true: 특정 타겟을 향해, false: 직진
    [SerializeField] private bool penetrateGround = false; // Ground 관통 옵션 추가
    [HideInInspector] public Transform targetTransform; // 타겟 Transform (useTargetTransform이 true일 때만 사용)
    [SerializeField] private Animator animator;

    [Header("프리팹 이름 (ObjectPool)")]
    [SerializeField] private LineRenderer warningLine;
    [SerializeField] private string laserPrefabName = "LaserBeam";
    [SerializeField] private string hitEffectName = "Fx_Hit";

    [Header("시간 설정")]
    [SerializeField] public float aimDuration = 1f;         // 조준 시간 (경고 포함)
    [SerializeField] public float freezeBeforeFire = 0.2f;  // 조준 완료 후 발사 전 대기
    [SerializeField] public float laserDuration = 2f;       // 레이저 지속 시간
    [SerializeField] public float fadeOutDuration = 0.5f;   // 페이드 아웃 시간
    [SerializeField] public float hitEffectInterval = 0.27f;

    [Header("시각적 효과")]
    [SerializeField] private bool useWarning = true;
    [SerializeField] private float maxLaserThickness = 1f;   // 레이저 최대 굵기

    private Vector2 targetPosition;
    private Vector2 finalHitPoint;
    private GameObject laserSprite;
    private bool isLaserActive = false;
    private Coroutine hitFxRoutine;

    public bool fromTrap;
    private Vector2 lockedDirection;
    private bool CanAim => useTargetTransform && targetTransform != null &&
        (fromTrap || BibleRuntime.CanPerceive(GetComponentInParent<EnemyController>(), targetTransform));
    public void StartLaser(int power)
    {
        if (isLaserActive) return;
        if (useTargetTransform && targetTransform && !CanAim) return;
        lockedDirection = Vector2.zero;
        damage = power;
        // 타겟 위치 계산
        CalculateTargetPosition();

        StartCoroutine(LaserSequence());
    }
    // LaserShooter.cs에 강제 정지 메서드 추가
    // 강제 정지 시에도 히트 FX 코루틴 안전 정리
    public void ForceStopLaser()
    {
        if (!isLaserActive) return;

        isLaserActive = false;

        // 진행 중인 모든 코루틴 정지
        StopAllCoroutines();

        // 별도로 돌던 히트 FX 코루틴 정지
        if (hitFxRoutine != null)
        {
            StopCoroutine(hitFxRoutine);
            hitFxRoutine = null;
        }

        // 경고선 비활성화
        if (warningLine != null)
        {
            warningLine.enabled = false;
        }

        // 레이저 스프라이트 정리
        if (laserSprite != null)
        {
            if (laserSprite.TryGetComponent(out FXController fxController))
            {
                fxController.ForceReleaseFX();
                laserSprite = null;
            }
        }
    }

    private void CalculateTargetPosition()
    {
        Vector2 startPos = firePoint.position;
        Vector2 direction;

        if (CanAim)
        {
            Vector2 targetPos = targetTransform.position;
            direction = (targetPos - startPos).normalized;
            lockedDirection = direction;
            targetPosition = startPos + direction * maxDistance;
        }
        else
        {
            direction = firePoint.right * Mathf.Sign(firePoint.parent.localScale.x);
            targetPosition = startPos + direction * maxDistance;
        }

        // Ground 관통 설정에 따라 처리
        if (penetrateGround)
        {
            finalHitPoint = targetPosition; // Ground 무시하고 최대 거리까지
        }
        else
        {
            RaycastHit2D hit = Physics2D.Raycast(startPos, direction, maxDistance, LayerMask.GetMask("Ground"));
            finalHitPoint = hit.collider != null ? hit.point : targetPosition;
        }
    }

    private IEnumerator LaserSequence()
    {
        isLaserActive = true;

        // 1. 경고선 표시 및 조준
        if (useWarning)
        {
            yield return StartCoroutine(ShowWarningAndAim());
        }

        // 2. 발사 전 잠시 대기
        yield return new WaitForSeconds(freezeBeforeFire);

        // 4. 레이저 발사
        yield return StartCoroutine(FireLaser());

        isLaserActive = false;

        // 레이저 완료 후 EnemyController에서 제거
        EnemyController enemyController = GetComponentInParent<EnemyController>();
        if (enemyController != null)
        {
            enemyController.activeLasers.Remove(this);
        }
    }
    private IEnumerator ShowWarningAndAim()
    {
        if (warningLine == null) yield break;

        warningLine.enabled = true;
        float timer = 0f;
        float warningDuration = aimDuration - freezeBeforeFire;

        while (timer < warningDuration)
        {
            if (CanAim)
            {
                Vector2 startPos = firePoint.position;
                Vector2 targetPos = targetTransform.position;
                Vector2 direction = (targetPos - startPos).normalized;
                lockedDirection = direction;

                // Ground 관통 설정에 따라 처리
                if (penetrateGround)
                {
                    finalHitPoint = startPos + direction * maxDistance;
                }
                else
                {
                    RaycastHit2D hit = Physics2D.Raycast(startPos, direction, maxDistance, LayerMask.GetMask("Ground"));
                    finalHitPoint = hit.collider != null ? hit.point : startPos + direction * maxDistance;
                }
            }

            warningLine.SetPosition(0, firePoint.position);
            warningLine.SetPosition(1, finalHitPoint);

            timer += Time.deltaTime;
            yield return null;
        }

        warningLine.enabled = false;
    }
    private IEnumerator FireLaser()
    {
        // 초기 스폰
        Vector2 startPos, endPos;
        RaycastHit2D groundHit;
        RecalculateHit(out startPos, out endPos, out groundHit);

        laserSprite = ObjectPoolManager.instance.GetGo(laserPrefabName, startPos);
        if (laserSprite == null)
        {
            Debug.LogError("레이저 스프라이트를 생성할 수 없습니다: " + laserPrefabName);
            yield break;
        }

        SetupLaserSprite(laserSprite, startPos, endPos);

        if (laserSprite.TryGetComponent(out LaserHitbox laserHitbox))
        {
            laserHitbox.SetHitBox(damage, magic, fromTrap);
        }

        // 등장이펙트
        yield return StartCoroutine(LaserAppearAnimation());

        // liveUpdate 꺼진 경우: 고정된 착탄점 FX 주기 표시 시작
        if (!liveUpdateDuringLaser && !penetrateGround && groundHit.collider != null)
        {
            // 레이저 본 동작 시간(페이드 제외)만큼만 반복
            float duration = Mathf.Max(0f, laserDuration - fadeOutDuration);
            hitFxRoutine = StartCoroutine(RepeatHitEffect(endPos, duration, hitEffectInterval));
        }

        // 본격 동작
        float t = 0f;
        float hitFxTimer = 0f; // 실시간 업데이트 때만 사용
        while (t < laserDuration - fadeOutDuration)
        {
            if (!isLaserActive) break;

            if (liveUpdateDuringLaser)
            {
                bool hitGroundNow = RecalculateHit(out startPos, out endPos, out groundHit);
                SetupLaserSprite(laserSprite, startPos, endPos);

                // 실시간 히트 이펙트
                if (!penetrateGround && hitGroundNow)
                {
                    hitFxTimer += Time.deltaTime;
                    if (hitFxTimer >= hitEffectInterval)
                    {
                        ObjectPoolManager.instance.GetGo(hitEffectName, endPos);
                        hitFxTimer = 0f;
                    }
                }
                else
                {
                    hitFxTimer = 0f;
                }
            }
            // else: 코루틴으로 FX 처리 중

            t += Time.deltaTime;
            yield return null;
        }

        // 페이드아웃
        yield return StartCoroutine(LaserFadeAnimation());

        // 히트 FX 코루틴 정리
        if (hitFxRoutine != null)
        {
            StopCoroutine(hitFxRoutine);
            hitFxRoutine = null;
        }

        // 정리
        if (laserSprite != null && laserSprite.TryGetComponent(out FXController fxController))
        {
            fxController.ForceReleaseFX();
            laserSprite = null;
        }
    }

    private void SetupLaserSprite(GameObject sprite, Vector2 start, Vector2 end)
    {
        Vector2 direction = (end - start).normalized;
        float length = Vector2.Distance(start, end);
        Vector2 center = (start + end) / 2f;

        // 위치/회전은 갱신
        sprite.transform.position = center;
        sprite.transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);

        // 두께(Y)는 유지하고 X(길이)만 갱신
        Vector3 cur = sprite.transform.localScale;
        sprite.transform.localScale = new Vector3(length, cur.y, 1f);
    }


    private IEnumerator LaserAppearAnimation()
    {
        if (laserSprite == null) yield break;

        float timer = 0f;
        float duration = 0.1f; // 빠르게 나타남
        Vector3 originalScale = laserSprite.transform.localScale;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float progress = timer / duration;

            Vector3 newScale = originalScale;
            newScale.y = Mathf.Lerp(0f, maxLaserThickness, progress);
            laserSprite.transform.localScale = newScale;

            yield return null;
        }

        Vector3 finalScale = originalScale;
        finalScale.y = maxLaserThickness;
        laserSprite.transform.localScale = finalScale;
    }

    private IEnumerator LaserFadeAnimation()
    {
        if (laserSprite == null) yield break;

        float timer = 0f;
        Vector3 currentScale = laserSprite.transform.localScale;

        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeOutDuration;

            Vector3 newScale = currentScale;
            newScale.y = Mathf.Lerp(maxLaserThickness, 0f, progress);
            laserSprite.transform.localScale = newScale;

            yield return null;
        }
    }

    private IEnumerator RepeatHitEffect(Vector2 position, float duration, float interval)
    {
        float timer = 0f;
        while (timer < duration)
        {
            ObjectPoolManager.instance.GetGo(hitEffectName, position);
            yield return new WaitForSeconds(interval);
            timer += interval;
        }
    }
    private bool RecalculateHit(out Vector2 startPos, out Vector2 endPos, out RaycastHit2D groundHit)
    {
        startPos = firePoint.position;
        Vector2 direction;

        if (CanAim)
        {
            Vector2 targetPos = targetTransform.position;
            direction = (targetPos - startPos).normalized;
            lockedDirection = direction;
        }
        else
        {
            direction = useTargetTransform && lockedDirection.sqrMagnitude > 0 ? lockedDirection :
                (Vector2)(firePoint.right * Mathf.Sign(firePoint.parent.localScale.x));
        }

        if (penetrateGround)
        {
            groundHit = default;
            endPos = startPos + direction * maxDistance;
            return false; // Ground 무시
        }
        else
        {
            groundHit = Physics2D.Raycast(startPos, direction, maxDistance, LayerMask.GetMask("Ground"));
            endPos = groundHit.collider != null ? groundHit.point : startPos + direction * maxDistance;
            return groundHit.collider != null;
        }
    }
}