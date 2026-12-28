using System.Collections;
using UnityEngine;
using Cinemachine;

public class EnemySpecialMove : MonoBehaviour
{
    [System.Serializable]
    public enum MoveType
    {
        Straight,    // 직선 이동
        Parabolic,   // 포물선 이동
        Teleport     // 순간이동
    }

    [System.Serializable]
    public enum AccelerationType
    {
        Constant,    // 등속 운동
        Accelerate,  // 가속 운동
        Decelerate   // 감속 운동
    }

    [Header("Move Settings")]
    [SerializeField] private MoveType moveType = MoveType.Straight;
    [SerializeField] private AccelerationType accelerationType = AccelerationType.Constant;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float accelerationRate = 2f; // 가속/감속 비율
    [SerializeField] private bool stopOnGround = false; // 그라운드 검출시 정지

    [Header("Parabolic Settings")]
    [SerializeField] private float arcHeight = 3f; // 포물선 높이

    [Header("Camera Shake Settings")]
    [SerializeField] private bool shakeOnStart = false; // 이동 시작 시 쉐이킹
    [SerializeField] private bool shakeOnEnd = false;   // 이동 종료 시 쉐이킹

    [Header("Target References")]
    [SerializeField] private Transform targetTransform; // 인스펙터에서 지정할 타겟

    [HideInInspector] public EnemyController enemyController;
    private GroundCheck groundCheck;
    private Coroutine currentMoveCoroutine;
    private float originalGravity;
    private bool isMoving = false;

    // 외부에서 설정할 동적 타겟 (EnemySightCheck에서 받아올 수 있음)
    public Transform DynamicTarget { get; set; }

    private void Awake()
    {
        TryGetComponent(out enemyController);
    }
    private void Start()
    {
        originalGravity = enemyController.body.gravityScale;
        if (stopOnGround && enemyController.groundCheck != null)
        {
            groundCheck = enemyController.groundCheck;
        }
    }

    // <summary>
    // 특수 이동 시작 (동적 타겟 사용 - 기본 설정)
    // </summary>
    public void StartMoveToTarget()
    {
        Transform target = DynamicTarget != null ? DynamicTarget : targetTransform;
        if (target && !BibleRuntime.CanPerceive(enemyController,target)) return;
        if (target == null)
        {
            Debug.LogWarning("이동할 타겟이 설정되지 않았습니다.");
            return;
        }

        StartMoveToPosition(target.position);
    }

    // <summary>
    // 특수 이동 시작 (동적 타겟 사용 - 설정 지정)
    // </summary>
    public void StartMoveToTarget(MoveType moveType, AccelerationType accelerationType = AccelerationType.Constant,
                                 float speed = 0f, bool stopOnGround = false, float arcHeight = 0f,
                                 bool shakeOnStart = false, bool shakeOnEnd = false)
    {
        Transform target = DynamicTarget != null ? DynamicTarget : targetTransform;
        if (target && !BibleRuntime.CanPerceive(enemyController,target)) return;
        if (target == null)
        {
            Debug.LogWarning("이동할 타겟이 설정되지 않았습니다.");
            return;
        }

        StartMoveToPosition(target.position, moveType, accelerationType, speed, stopOnGround, arcHeight, shakeOnStart, shakeOnEnd);
    }

    // <summary>
    // 특수 이동 시작 (지정된 위치로 - 기본 설정)
    // </summary>
    public void StartMoveToPosition(Vector2 targetPosition)
    {
        StartMoveToPosition(targetPosition, moveType, accelerationType, moveSpeed, stopOnGround, arcHeight, shakeOnStart, shakeOnEnd);
    }

    // <summary>
    // 특수 이동 시작 (지정된 위치로 - 설정 지정)
    // </summary>
    public void StartMoveToPosition(Vector2 targetPosition, MoveType moveType, AccelerationType accelerationType = AccelerationType.Constant,
                                   float speed = 0f, bool stopOnGround = false, float arcHeight = 0f,
                                   bool shakeOnStart = false, bool shakeOnEnd = false)
    {
        if (isMoving)
            StopMove();

        // 매개변수로 받은 값들을 사용 (0이면 기본값 사용)
        MoveType currentMoveType = moveType;
        AccelerationType currentAccelType = accelerationType;
        float currentSpeed = speed > 0 ? speed : this.moveSpeed;
        bool currentStopOnGround = stopOnGround;
        float currentArcHeight = arcHeight != 0f ? arcHeight : this.arcHeight;
        bool currentShakeOnStart = shakeOnStart;
        bool currentShakeOnEnd = shakeOnEnd;

        // 거리 체크 추가
        float distance = Vector2.Distance(transform.position, targetPosition);
        if (distance < 0.1f)
        {
            return;
        }

        isMoving = true; // 코루틴 시작 전에 미리 설정

        // 시작 시 쉐이킹
        if (currentShakeOnStart)
        {
            TriggerCameraShake();
        }

        switch (currentMoveType)
        {
            case MoveType.Straight:
                currentMoveCoroutine = StartCoroutine(MoveStraight(targetPosition, currentAccelType, currentSpeed, currentStopOnGround, currentShakeOnEnd));
                break;
            case MoveType.Parabolic:
                currentMoveCoroutine = StartCoroutine(MoveParabolic(targetPosition, currentAccelType, currentSpeed, currentStopOnGround, currentArcHeight, currentShakeOnEnd));
                break;
            case MoveType.Teleport:
                TeleportToPosition(targetPosition, currentShakeOnStart, currentShakeOnEnd);
                break;
        }
    }

    // <summary>
    // 현재 위치에서 홀드 (정지) - 기본 설정
    // </summary>
    public void StartHold(float duration)
    {
        StartHold(duration, shakeOnStart, shakeOnEnd);
    }

    // <summary>
    // 현재 위치에서 홀드 (정지) - 쉐이킹 설정 지정
    // </summary>
    public void StartHold(float duration, bool shakeOnStart = false, bool shakeOnEnd = false)
    {
        if (isMoving)
            StopMove();

        isMoving = true;

        // 시작 시 쉐이킹
        if (shakeOnStart)
        {
            TriggerCameraShake();
        }

        currentMoveCoroutine = StartCoroutine(HoldPosition(duration, shakeOnEnd));
    }

    // <summary>
    // 이동 중지
    // </summary>
    public void StopMove()
    {
        if (currentMoveCoroutine != null)
        {
            StopCoroutine(currentMoveCoroutine);
            currentMoveCoroutine = null;
        }

        isMoving = false;

        if (enemyController?.body != null)
        {
            enemyController.body.linearVelocity = Vector2.zero;
            enemyController.body.angularVelocity = 0f;
        }

        RestoreGravity();
    }


    // <summary>
    // 직선 이동
    // </summary>
    private IEnumerator MoveStraight(Vector2 targetPosition, AccelerationType accelType, float speed, bool checkGround, bool shakeOnEnd)
    {
        DisableGravity();

        Vector2 startPosition = transform.position;
        float totalDistance = Vector2.Distance(startPosition, targetPosition);
        float journeyLength = 0f;

        while (journeyLength < totalDistance)
        {
            // 그라운드 검출 체크
            if (checkGround && groundCheck != null && groundCheck.grounded)
            {
                break;
            }

            // 현재 속도 계산 (가속도 타입에 따라)
            float currentSpeed = CalculateSpeed(journeyLength / totalDistance, accelType, speed);

            // 이동
            float step = currentSpeed * Time.fixedDeltaTime;
            journeyLength += step;

            Vector2 currentPosition = Vector2.MoveTowards(transform.position, targetPosition, step);
            enemyController.body.MovePosition(currentPosition);

            // 목표 도달 체크
            if (Vector2.Distance(transform.position, targetPosition) < 0.1f)
            {
                break;
            }

            yield return new WaitForFixedUpdate();
        }

        // 최종 위치 설정
        enemyController.body.MovePosition(targetPosition);
        EndMove(shakeOnEnd);
    }

    // <summary>
    // 포물선 이동
    // </summary>
    private IEnumerator MoveParabolic(Vector2 targetPosition, AccelerationType accelType, float speed, bool checkGround, float height, bool shakeOnEnd)
    {
        DisableGravity();

        Vector2 startPosition = transform.position;
        float totalDistance = Vector2.Distance(startPosition, targetPosition);
        float duration = totalDistance / speed;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            // 그라운드 검출 체크
            if (checkGround && groundCheck != null && groundCheck.grounded)
            {
                break;
            }

            float t = elapsedTime / duration;

            // 가속도 타입에 따른 t 값 조정
            float adjustedT = CalculateTimeProgress(t, accelType);

            // 직선 경로상의 위치 계산
            Vector2 linearPosition = Vector2.Lerp(startPosition, targetPosition, adjustedT);

            // 포물선 높이 계산 (자연스러운 호 형태)
            // sin 함수를 사용해서 0%에서 0, 50%에서 최대값, 100%에서 0이 되도록
            float arcOffset = Mathf.Sin(adjustedT * Mathf.PI) * height;

            // 최종 위치 = 직선 위치 + 높이 오프셋
            Vector2 currentPosition = new Vector2(linearPosition.x, linearPosition.y + arcOffset);

            enemyController.body.MovePosition(currentPosition);

            elapsedTime += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        // 최종 위치 설정
        enemyController.body.MovePosition(targetPosition);
        EndMove(shakeOnEnd);
    }

    // <summary>
    // 순간이동
    // </summary>
    private void TeleportToPosition(Vector2 targetPosition, bool shakeOnStart = false, bool shakeOnEnd = false)
    {
        isMoving = true;

        // 시작 시 쉐이킹 (인자로 받은 값 우선)
        if (shakeOnStart)
        {
            TriggerCameraShake();
        }
        transform.position = targetPosition;
        EndMove(shakeOnEnd);
    }

    // <summary>
    // 위치 홀드 (정지)
    // </summary>
    private IEnumerator HoldPosition(float duration, bool shakeOnEnd = false)
    {
        DisableGravity();

        Vector2 holdPosition = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            // 위치 고정
            enemyController.body.MovePosition(holdPosition);
            enemyController.body.linearVelocity = Vector2.zero;

            elapsedTime += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        EndMove(shakeOnEnd);
    }

    // <summary>
    // 가속도 타입에 따른 속도 계산
    // </summary>
    private float CalculateSpeed(float progress, AccelerationType accelType, float speed)
    {
        switch (accelType)
        {
            case AccelerationType.Constant:
                return speed;
            case AccelerationType.Accelerate:
                return Mathf.Lerp(speed * 0.3f, speed * accelerationRate, progress);
            case AccelerationType.Decelerate:
                return Mathf.Lerp(speed * accelerationRate, speed * 0.3f, progress);
            default:
                return speed;
        }
    }

    // <summary>
    // 가속도 타입에 따른 시간 진행 조정 (포물선용)
    // </summary>
    private float CalculateTimeProgress(float t, AccelerationType accelType)
    {
        switch (accelType)
        {
            case AccelerationType.Constant:
                return t;
            case AccelerationType.Accelerate:
                return t * t; // 제곱으로 가속
            case AccelerationType.Decelerate:
                return Mathf.Sqrt(t); // 제곱근으로 감속
            default:
                return t;
        }
    }

    // <summary>
    // 중력 비활성화
    // </summary>
    private void DisableGravity()
    {
        if (enemyController.body != null)
            enemyController.body.gravityScale = 0f;
    }

    // <summary>
    // 중력 복원
    // </summary>
    private void RestoreGravity()
    {
        if (enemyController.body != null)
            enemyController.body.gravityScale = originalGravity;
    }

    // <summary>
    // 이동 종료 처리
    // </summary>
    private void EndMove(bool shakeOnEnd = false)
    {
        // 종료 시 쉐이킹
        if (shakeOnEnd)
        {
            TriggerCameraShake();
        }

        isMoving = false;
        RestoreGravity();

        if (enemyController.body != null)
            enemyController.body.linearVelocity = Vector2.zero;

        currentMoveCoroutine = null;
    }

    // <summary>
    // 카메라 쉐이킹 트리거
    // </summary>
    private void TriggerCameraShake()
    {
        enemyController.ShakeCamera();
    }

    // <summary>
    // 현재 이동 중인지 확인
    // </summary>
    public bool IsMoving => isMoving;

    // <summary>
    // EnemyController CleanUp 시 호출할 정리 메서드
    // </summary>
    public void CleanUp()
    {
        StopMove();
        DynamicTarget = null;
    }

    private void OnEnable()
    {
        // 컴포넌트 활성화 시 초기화
    }

    private void OnDisable()
    {
        if (isMoving)
        {
            StopMove();
        }
    }

    private void OnDestroy()
    {
        StopMove();
    }

    // 디버그용 기즈모
    private void OnDrawGizmosSelected()
    {
        if (targetTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, targetTransform.position);
            Gizmos.DrawWireSphere(targetTransform.position, 0.5f);
        }

        if (DynamicTarget != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(transform.position, DynamicTarget.position);
            Gizmos.DrawWireSphere(DynamicTarget.position, 0.3f);
        }
    }
}