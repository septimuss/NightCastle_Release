using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [Header("이동 지점")]
    [SerializeField] private Transform pointA; // 시작 위치
    [SerializeField] private Transform pointB; // 도착 위치

    [Header("타이머 설정")]
    [SerializeField] private float pauseDuration = 2f; // 이동 중 대기시간
    [SerializeField] private float waitAtBDuration = 5f; // B 위치에서 대기시간
    [SerializeField] private float moveSpeed = 2f; // 이동 속도 (단위/초)

    // 플랫폼 상태 정의
    private enum PlatformState
    {
        IdleAtA,    // A 위치에서 대기
        MovingToB,  // B 위치로 이동 중
        WaitingAtB, // B 위치에서 대기
        MovingToA,  // A 위치로 이동 중
        Paused      // 이동 중 일시 정지
    }

    private PlatformState currentState; // 현재 플랫폼 상태
    private float pauseTimer; // 일시 정지 타이머
    private float waitAtBTimer; // B 위치 대기 타이머
    private bool playerOnPlatform; // 플레이어 탑승 여부
    private Vector3 startPosition; // 이동 시작 위치
    private Vector3 targetPosition; // 이동 목표 위치
    private float moveProgress; // 이동 진행도 (0~1)
    private Rigidbody2D rb; // 플랫폼의 Rigidbody2D
    private int playerContactCount = 0; // 플레이어 접촉 수
    private bool playerDashingOnPlatform; // 플레이어가 이 플랫폼 위에서 대쉬 중인지

    private void Start()
    {
        // 필요한 컴포넌트 확인
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // BoxCollider2D가 있는지 확인
        BoxCollider2D platformCollider = GetComponent<BoxCollider2D>();
        if (platformCollider == null)
        {
            Debug.LogError("MovingPlatform에는 BoxCollider2D 컴포넌트가 필요합니다!");
        }

        // PlatformEffector2D가 있는지 확인
        PlatformEffector2D platformEffector = GetComponent<PlatformEffector2D>();
        if (platformEffector == null)
        {
            Debug.LogError("MovingPlatform에는 PlatformEffector2D 컴포넌트가 필요합니다!");
        }

        // 이동 지점이 설정되었는지 확인
        if (pointA == null || pointB == null)
        {
            Debug.LogError("MovingPlatform에는 pointA와 pointB가 모두 설정되어야 합니다!");
        }

        // 초기 상태 설정
        currentState = PlatformState.IdleAtA;
        transform.position = pointA.position;
        startPosition = pointA.position;
        targetPosition = pointB.position;
        playerOnPlatform = false;
        pauseTimer = 0f;
        waitAtBTimer = 0f;
        moveProgress = 0f;
    }

    private void FixedUpdate()
    {
        if (rb == null || pointA == null || pointB == null) return;

        // 상태에 따른 플랫폼 이동 처리
        Vector3 newPosition = transform.position;

        switch (currentState)
        {
            case PlatformState.IdleAtA:
                // A 위치에서 대기 중, 플레이어가 올라타면 이동 시작
                if (playerOnPlatform)
                {
                    currentState = PlatformState.MovingToB;
                    startPosition = transform.position;
                    targetPosition = pointB.position;
                    moveProgress = 0f;
                }
                break;

            case PlatformState.MovingToB:
                // B 지점으로 이동
                if (playerOnPlatform && !playerDashingOnPlatform)
                {
                    // 플레이어가 타고 있고, 대쉬 중이 아닐 때만 이동
                    float distance = Vector3.Distance(startPosition, targetPosition);
                    moveProgress += Time.fixedDeltaTime * moveSpeed / Mathf.Max(0.1f, distance);

                    float t = Mathf.SmoothStep(0f, 1f, moveProgress);
                    newPosition = Vector3.Lerp(startPosition, targetPosition, t);

                    if (moveProgress >= 1f)
                    {
                        currentState = PlatformState.WaitingAtB;
                        waitAtBTimer = 0f;
                    }
                }
                else
                {
                    // (1) 플레이어가 플랫폼을 떠났거나
                    // (2) 플레이어가 플랫폼 위에서 대쉬를 시작한 경우
                    currentState = PlatformState.Paused;
                    pauseTimer = 0f;
                }
                break;


            case PlatformState.Paused:
                // 일시정지
                pauseTimer += Time.fixedDeltaTime;

                if (playerOnPlatform && !playerDashingOnPlatform)
                {
                    // 플레이어가 플랫폼 위에 있지만 대쉬 중이 아닐 때만
                    // 다시 B 방향으로 이동 재개
                    currentState = PlatformState.MovingToB;
                }
                else if (!playerOnPlatform && pauseTimer >= pauseDuration)
                {
                    // 플레이어가 완전히 떠난 상태에서만
                    // pauseDuration 경과 후 A 방향으로 복귀
                    currentState = PlatformState.MovingToA;
                    startPosition = transform.position;
                    targetPosition = pointA.position;
                    moveProgress = 0f;
                }
                break;


            case PlatformState.WaitingAtB:
                // B 위치에서 대기 중
                waitAtBTimer += Time.fixedDeltaTime;

                if (waitAtBTimer >= waitAtBDuration)
                {
                    // 일정 시간 후 A로 돌아감
                    currentState = PlatformState.MovingToA;
                    startPosition = transform.position;
                    targetPosition = pointA.position;
                    moveProgress = 0f;
                }
                break;

            case PlatformState.MovingToA:
                // A 위치로 돌아가는 중
                float returnDistance = Vector3.Distance(startPosition, targetPosition);
                moveProgress += Time.fixedDeltaTime * moveSpeed / Mathf.Max(0.1f, returnDistance);

                // 부드러운 이동을 위해 SmoothStep 사용
                float tReturn = Mathf.SmoothStep(0f, 1f, moveProgress);
                newPosition = Vector3.Lerp(startPosition, targetPosition, tReturn);

                // A에 도착했으면 A에서 대기 상태로 전환
                if (moveProgress >= 1f)
                {
                    currentState = PlatformState.IdleAtA;
                }
                break;
        }

        // 물리 기반 이동 적용
        rb.MovePosition(newPosition);
    }
    /// <summary>
    /// 플레이어가 이 플랫폼 위에서 대쉬를 시작/종료할 때 PlayerController에서 호출
    /// </summary>
    public void SetPlayerDashingOnPlatform(bool isDashing)
    {
        playerDashingOnPlatform = isDashing;
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("PlayerBody"))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                // 접촉점의 법선이 위쪽을 향하면 플레이어가 플랫폼 위에 있다고 판단
                if (contact.normal.y < 0.5f)
                {
                    playerContactCount++;
                    playerOnPlatform = playerContactCount > 0;
                    break;
                }
            }
        }
    }
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("PlayerBody"))
        {
            playerContactCount = Mathf.Max(0, playerContactCount - 1);
            playerOnPlatform = playerContactCount > 0;

            // 더 이상 플레이어가 이 플랫폼에 없으면 대쉬 플래그도 초기화
            if (!playerOnPlatform)
            {
                playerDashingOnPlatform = false;
            }
        }
    }

}