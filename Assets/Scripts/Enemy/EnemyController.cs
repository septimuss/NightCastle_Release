using Cinemachine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyController : PoolAble
{
    [SerializeField] public GameObject[] sprites;
    [SerializeField] private int perDay;
    [SerializeField] public bool isBoss;
    public bool isBibleTrap, excludeFromBible;
    [System.NonSerialized] public bool spawnedByBoss;
    public bool SeesGrace => isBoss || spawnedByBoss || isBibleTrap;
    public int BibleRoom { get; private set; }
    public static void SetLineage(GameObject child, EnemyController parent)
    {
        if (!child || !child.TryGetComponent(out EnemyController controller)) return;
        controller.spawnedByBoss = parent && (parent.isBoss || parent.spawnedByBoss);
        if (controller.sightCheck) controller.sightCheck.Reevaluate();
    }
    [SerializeField] public EStringType bossName; // boss일 경우 이름표시용 enum. 임시 변수.

    [HideInInspector] public float attackRange;  //EnemyCombat에서 받아온다. 스프라이트 별로 설정이 다르기 때문.
    [HideInInspector] public float moveSpeed;   //EnemyCombat에서 받아온다. 스프라이트 별로 설정이 다르기 때문.
    [HideInInspector] public bool superArmor;   //EnemyCombat에서 받아온다. 스프라이트 별로 설정이 다르기 때문.
    [HideInInspector] public EnemySightCheck sightCheck;
    [HideInInspector] public Rigidbody2D body;
    [HideInInspector] public FXManager effect;
    [HideInInspector] public StatsManager statsManager;
    [HideInInspector] public DropManager dropInfo;
    [HideInInspector] public GroundCheck groundCheck;
    [HideInInspector] public Animator animator;
    [HideInInspector] public EnemyCombat enemyCombat;
    [HideInInspector] public Transform originTransform;
    [HideInInspector] public GameObject activeSprite;
    [HideInInspector] public WallCrawler crawler;
    [HideInInspector] public List<LaserShooter> activeLasers = new List<LaserShooter>();

    private float originDir;
    private bool isDead;
    public bool CanReceiveBibleHit => !isDead && !excludeFromBible && !isBibleTrap;
    private float currentSpeed; // 가속도 변화를 위한 저장값
    private float elapsedTime; // 가속도 변화를 위한 저장값
    private float initGravity; // 중력도 초기값. 초기화 시 사용
    [Header("Wave Mode")]
    [SerializeField] private bool waveMode = false;
    [SerializeField] private int waveLevel = 1;

    [Header("Config")]
    [SerializeField] public bool playDeathFX = true; // 사망 시 연출 표시 여부
    [SerializeField] private bool drop = true; // 사망 시 소울을 드랍하면 체크
    [SerializeField] private string hitFXName = "Fx_Hit";
    [SerializeField] private string deathPrefabName; // Legacy migration inventory only
    [SerializeField] private DeathEffectProfile deathProfile;
    public DeathCompletion DeathResult { get; private set; }
    private readonly DeathVisualSnapshot deathPose = new();
    private int deathGeneration;
    public int SpawnGeneration => deathGeneration;
    internal bool NCZLethal { get; private set; }
    internal Sprite NCZLastSprite => deathPose.parts.Count == 0 ? null : deathPose.parts[0].sprite;

    private void OnDisable()
    {
        spawnedByBoss = false;
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= CachePose;
    }

    private void CachePose(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
    {
        if (!isDead && camera.cameraType == CameraType.Game && activeSprite &&
            (camera.cullingMask & (1 << activeSprite.layer)) != 0)
            deathPose.Capture();
    }
    [SerializeField] private CinemachineImpulseSource impulseSource; // 쉐이킹용 Impulse Source
    [HideInInspector] public bool disableDropOnDeath = false;   // 소환수가 드롭을 하지 않도록 하는 플래그 추가

    [Header("Flying Patrol Settings")]
    [SerializeField] public bool useFlyingPatrol;
    [SerializeField] private float patrolRange = 8f;           // X축 왕복 거리
    [SerializeField] private float baseDistanceFromPlayer = 5f; // 플레이어와의 기본 거리
    [SerializeField] private float distanceVariation = 2f;     // 거리 변화량
    [SerializeField] private float heightOffset = 3f;          // 플레이어보다 높은 최소 거리
    [SerializeField] private float heightUpdateDelay = 2f;     // 플레이어 높이 반응 지연시간
    [SerializeField] private float patrolArcHeight = 2.0f; // 패트롤 포물선 높이(조절용)

    private EnemySummoner summoner; // 소환 기능
    private EnemySpecialMove special; // 통합 이동 모듈
    private Coroutine patrolCoroutine;
    private int patrolSessionId = 0;  // 코루틴 취소 토큰(세션ID)

    private Vector2 patrolStartPoint;
    private Vector2 patrolEndPoint;
    private Vector2 currentTarget;

    [Header("Rotation Settings")]
    [SerializeField] public bool enableRotation = false;
    [SerializeField] public bool instantRotation = false; // 즉시 회전 여부
    [SerializeField] public float rotationSpeed = 180f; // 초당 회전 속도 (도)
    [SerializeField] public float maxRotationAngle = 90f; // 최대 회전 각도
    [SerializeField] public bool clampRotation = false; // 회전 각도 제한 여부
    private float initialRotation; // 초기 회전값 저장
    private Vector2 lastPosition;
    private bool hasLastPosition;

    [Header("블랙홀 효과 사용 시 등록")]
    public BlackHole blackHole;

    private float lastPlayerHeight;
    private float targetDistanceFromPlayer;
    private bool isMovingRight = true;
    private bool isPatrolling = false;

    private Coroutine accelCoroutine;

    public delegate void DeadDelegate();
    public event DeadDelegate OnDeadEvent;


    public void Awake()
    {
        originDir = transform.localScale.x;
        initialRotation = transform.eulerAngles.z;
        TryGetComponent(out body);
        TryGetComponent(out statsManager);
        TryGetComponent(out groundCheck);
        TryGetComponent(out dropInfo);
        if (useFlyingPatrol)
        {
            TryGetComponent(out special);
        }
        initGravity = body.gravityScale;
        // EnemyCrawler 컴포넌트 캐싱 추가
        if (TryGetComponent(out WallCrawler _crawler))
        {
            crawler = _crawler;
        }
        // EnemySummoner 컴포넌트 캐싱
        if (TryGetComponent(out EnemySummoner _summoner))
        {
            summoner = _summoner;
        }
    }

    private void OnEnable()
    {
        BibleRoom = BibleRuntime.Room;
        spawnedByBoss = false;
        // 현재 Day를 perDay로 나눠서 스프라이트 순서랑 대조한다. perDay마다 다음 스프라이트가 출력되는 방식.
        for (int i = 0; i < sprites.Length; i++)
        {
            activeSprite = sprites[i];
            if (waveMode)
            {
                activeSprite.SetActive(true);
                statsManager.currentLevel = waveLevel;
                break;
            }
            if (Mathf.Abs(WorldTime.WorldTime.Instance.currentTime.days / perDay) == i)
            {
                activeSprite.SetActive(true);
                statsManager.currentLevel = i + 1;
                // stats.csv에 데이터가 들어있다는 전제. (1렙은 0 + 1)
                break;
            }
            else
            {
                // 만약 Day가 최대값을 넘겨버리면 배열에서 마지막 스프라이트로 고정 
                if(WorldTime.WorldTime.Instance.currentTime.days >= perDay * sprites.Length && i == sprites.Length -1)
                {
                    activeSprite.SetActive(true);
                    statsManager.currentLevel = i + 1;
                    break;
                }
                activeSprite.SetActive(false);
            }
        }
        if(activeSprite != null)
        {
            if(activeSprite.TryGetComponent(out FXManager _effect))
            {
                effect = _effect;
            }
            if(activeSprite.TryGetComponent(out Animator _animator))
            {
                animator = _animator;
            }
            if(activeSprite.TryGetComponent(out EnemyCombat _combat))
            {
                enemyCombat = _combat;
                attackRange = _combat.attackRange;
                moveSpeed = _combat.moveSpeed;
                superArmor = _combat.superArmor;
            }
            sightCheck = GetComponentInChildren<EnemySightCheck>();
        }
        deathGeneration++;
        disableDropOnDeath = false;
        DeathResult = null;
        NCZLethal = false;
        deathPose.Bind(activeSprite);
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += CachePose;
        lastPosition = transform.position;
        hasLastPosition = true;
        statsManager.SetBaseStats(statsManager.charaterId, statsManager.currentLevel);
        effect.Init();
        ResetCurrentSpeed();
        isDead = false;
        gameObject.transform.localScale = new Vector3(originDir, 1f, 1f);
        StartCoroutine(InitializeDelay());
    }

    private IEnumerator InitializeDelay()
    {
        yield return new WaitForSecondsRealtime(0.1f);
        if (isBoss)
        {
            string name = bossName.ToString();
            InGameUIManager.Instance.bossUI.chp = statsManager.stats.currentHp;
            InGameUIManager.Instance.bossUI.mhp = statsManager.stats.maxHp;
            InGameUIManager.Instance.bossUI.bossName.text = Parser.Instance.FindStringByEnum(name);
            InGameUIManager.Instance.bossUI.ToggleHpBar(true);
        }
    }

    private void FixedUpdate()
    {
        if (!isDead)
        {
            if (statsManager.stats.currentHp <= 0)
                ResolveDeath(playDeathFX, drop, true);
            else
                Damaged();
        }
        // 이동 방향(델타) 계산용 캐시
        lastPosition = transform.position;
        hasLastPosition = true;
    }
    public void Damaged()
    {
        if (statsManager.damaged)
        {
            if (isBoss)
            {
                InGameUIManager.Instance.bossUI.chp = statsManager.stats.currentHp;
            }
            if (!superArmor)
            {
                // 슈퍼아머가 아니면 데미지 모션 및 경직 처리
                ChangeVelocity(0f);
                animator.SetTrigger("damaged");
            }
            statsManager.damaged = false;
            effect.PlayHitFX(hitFXName);
        }
    }

    public void Dead(bool deathFX, bool drop) => ResolveDeath(deathFX, drop, false);

    private void ResolveDeath(bool deathFX, bool drop, bool lethal)
    {
        if (isDead)
        {
            if (DeathCompletion.Trace) DeathResult?.Log("duplicate " + System.Environment.StackTrace);
            return;
        } // 중복 호출 방어
        isDead = true;
        NCZLethal = lethal;
        DeathResult = new DeathCompletion();
        if (DeathCompletion.Trace) DeathResult.Log($"{name} gen={deathGeneration} lethal={lethal} hp={statsManager.stats.currentHp} fx={deathFX} drop={drop} disabled={disableDropOnDeath} boss={isBoss}");
        if (!lethal && DeathCompletion.Trace) DeathResult.Log(System.Environment.StackTrace);
        if (deathFX)
        {
            DeathEffectController fx = null;
            try
            {
                if (deathPose.parts.Count == 0) deathPose.Capture();
                if (deathPose.parts.Count == 0) DeathResult.Finish("no pose");
                else
                {
                    if (DeathCompletion.Trace) DeathResult.Log("sprite=" + deathPose.parts[0].sprite.name);
                    var go = ObjectPoolManager.instance.GetGo("DeathEffect", transform.position);
                    if (go && go.TryGetComponent(out fx))
                        fx.Play(deathPose, isBoss, DeathResult, deathProfile);
                    else DeathResult.Finish("pool unavailable");
                }
            }
            catch (System.Exception ex)
            {
                DeathResult.Finish("lease failed");
                Debug.LogException(ex);
                if (fx) fx.End("lease failed");
            }
            try
            {
                if (isBoss && bossName == EStringType.NAME_ELIGOS)
                    GameObject.Find("ObjectMover")?.GetComponent<ObjectMover>()?.MoveToOriginal();
                if (SoundManager.Instance)
                    SoundManager.Instance.PlaySound2D("enemyDead", 0f, false, SoundType.SFX);
            }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }
        else DeathResult.Finish("skipped");
        if (lethal) Damaged();
        OnDeadEvent?.Invoke();
        if (drop && !disableDropOnDeath)
        {
            dropInfo.DropSoul(effect.fxNode.transform.position);
        }
        effect.DashFX(false, 0f);
        if (isBoss)
        {
            if (EStringType.NAME_NIGHTKING == bossName)
            {
                Debug.Log(bossName);
                DataBase.Instance.SetBossDefeated("NightBoss");
            }
        }
        if (SteamAchievementManager.I != null)
        {
            if (isBoss)
            {
                SteamAchievementManager.I.RegisterBossKill(bossName);
            }
            else
            {
                SteamAchievementManager.I.AddEnemyKill(1);
            }
        }
        CleanUp();
    }

    // 현재 안씀
    public void ChangeVelocity(float _multiply)
    {
        body.linearVelocity = new Vector2(gameObject.transform.localScale.x * moveSpeed * _multiply, 0f);
    }

    public void Rotation()
    {
        if (crawler != null)
        {
            crawler.ReverseDirection();
        }
        // localScale.x 반전
        float x = transform.localScale.x;
        x = x * -1f;
        transform.localScale = new Vector3(x, 1, 1);
    }
    // 공격거리보다 가까우면 true, 멀면 false / DistanceCheck랑 같은 함수인데 편의상 만듬
    public bool Attackable(Transform target)
    {
        if (!target || !BibleRuntime.CanPerceive(this,target)) return false;
        float distanceX = Mathf.Abs(target.position.x - transform.position.x);
        float distanceY = Mathf.Abs(target.position.y - transform.position.y);

        if (distanceX > attackRange | distanceY > attackRange)
        {
            return false;
        }
        else
        {
            return true;
        }
    }
    public void RotateToTarget()
    {
        if (!enableRotation || sightCheck.target == null) return;

        Vector2 targetPos = sightCheck.target.transform.position;
        Vector2 direction = (targetPos - (Vector2)transform.position).normalized;

        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (transform.localScale.x < 0)
        {
            targetAngle += 180f;
        }

        // 각도 제한 적용
        if (clampRotation)
        {
            float angleDiff = Mathf.DeltaAngle(initialRotation, targetAngle);
            if (Mathf.Abs(angleDiff) > maxRotationAngle)
            {
                targetAngle = initialRotation + Mathf.Sign(angleDiff) * maxRotationAngle;
            }
        }

        // 즉시 회전 또는 부드러운 회전
        if (instantRotation)
        {
            transform.rotation = Quaternion.Euler(0, 0, targetAngle);
        }
        else
        {
            float currentAngle = transform.eulerAngles.z;
            float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, 0, newAngle);
        }
    }
    public void RotateToMoveDirection(float minMoveSqrMag = 0.0001f)
    {
        if (!enableRotation) return;

        // 1) 물리 속도 우선 (AddForce 기반 이동)
        Vector2 dir = (body != null) ? body.linearVelocity : Vector2.zero;

        // 2) MovePosition 기반 이동 대비: 프레임간 위치 델타 fallback
        if (dir.sqrMagnitude < minMoveSqrMag && hasLastPosition)
        {
            Vector2 delta = (Vector2)transform.position - lastPosition;
            dir = delta;
        }

        if (dir.sqrMagnitude < minMoveSqrMag) return; // 거의 안 움직이면 회전 안 함

        dir.Normalize();
        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // RotateToTarget()과 동일하게 localScale.x 반전 고려 (:contentReference[oaicite:1]{index=1})
        if (transform.localScale.x < 0)
            targetAngle += 180f;

        // 각도 제한(클램프) 로직 동일 (:contentReference[oaicite:2]{index=2})
        if (clampRotation)
        {
            float angleDiff = Mathf.DeltaAngle(initialRotation, targetAngle);
            if (Mathf.Abs(angleDiff) > maxRotationAngle)
                targetAngle = initialRotation + Mathf.Sign(angleDiff) * maxRotationAngle;
        }

        // 즉시/부드러운 회전 로직 동일 (:contentReference[oaicite:3]{index=3})
        if (instantRotation)
        {
            transform.rotation = Quaternion.Euler(0, 0, targetAngle);
        }
        else
        {
            float currentAngle = transform.eulerAngles.z;
            float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, 0, newAngle);
        }
    }
    public bool MaxRotateOut()
    {
        if (!sightCheck || !sightCheck.target) return false;
        Vector2 targetPos = sightCheck.target.transform.position;
        Vector2 direction = (targetPos - (Vector2)transform.position).normalized;

        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (transform.localScale.x < 0)
        {
            targetAngle += 180f;
        }
        float angleDiff = Mathf.DeltaAngle(initialRotation, targetAngle);
        if (Mathf.Abs(angleDiff) > maxRotationAngle)
        {
            return true; // 최대 회전 각도를 초과함
        }
        else
        {
            return false; // 최대 회전 각도를 초과하지 않음
        }
    }

    public bool ResetRotation()
    {
        if (!enableRotation) return true;

        if (instantRotation)
        {
            transform.rotation = Quaternion.Euler(0, 0, initialRotation);
            return true;
        }

        float currentAngle = transform.eulerAngles.z;
        float angleDiff = Mathf.Abs(Mathf.DeltaAngle(currentAngle, initialRotation));

        if (angleDiff < 1f)
        {
            transform.rotation = Quaternion.Euler(0, 0, initialRotation);
            return true;
        }

        float newAngle = Mathf.MoveTowardsAngle(currentAngle, initialRotation, rotationSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0, 0, newAngle);
        return false;
    }
    // X나 Y축에서 _distance보다 가까우면 true, 멀면 false
    public bool DistanceCheck(Transform target, float _distance)
    {
        if (!target || !BibleRuntime.CanPerceive(this,target)) return false;
        float distanceX = Mathf.Abs(target.position.x - transform.position.x);
        float distanceY = Mathf.Abs(target.position.y - transform.position.y);

        if (distanceX > _distance | distanceY > _distance)
        {
            return false;
        }
        else
        {
            return true;
        }
    }
    public void TrackingTarget(Transform target)
    {
        if (!target || !BibleRuntime.CanPerceive(this,target)) return;
        float dir = Mathf.Sign(target.position.x - transform.position.x);

        if (!Mathf.Approximately(dir, transform.localScale.x))
        {
            Rotation();
        }
    }
    public Vector2 GetRandomPositionAround(Transform _target, float _xRange, float _yRange)
    {
        // x, y의 랜덤한 값을 지정된 범위 내에서 생성
        float randomX = Random.Range(-_xRange, _xRange);
        float randomY = Random.Range(-_yRange, _yRange);

        // 새로운 랜덤 위치 계산
        Vector2 randomPosition = new Vector2(
            _target.position.x + randomX,
            _target.position.y + randomY
        );

        return randomPosition;
    }
    public void ChangeCurrentSpeed(float _maxSpeed, float _accelerationDuration, bool _increase)
    {
        // 경과 시간을 갱신
        elapsedTime += Time.fixedDeltaTime;

        // 비선형 가속도 적용 
        float t = elapsedTime / _accelerationDuration;
        float nonlinearFactor;
        if (_increase)
        {
            nonlinearFactor = Mathf.SmoothStep(0, 1, t); // 0에서 1로 비선형 증가
        }
        else
        {
            nonlinearFactor = Mathf.SmoothStep(1, 0, t); // 1에서 0으로 비선형 증가
        }
        // 속도 계산 (비선형 가속도를 반영) moveSpeed가 시작값이 된다.
        currentSpeed = Mathf.Lerp(moveSpeed, _maxSpeed, nonlinearFactor);
    }
    public void ResetCurrentSpeed()
    {
        currentSpeed = moveSpeed;
        elapsedTime = 0f;
    }

    public void FlyHorizontal(float _maxSpeed)
    {
        Vector2 direction = new Vector2(transform.localScale.x * moveSpeed, 0f);
        if(body.linearVelocity.magnitude < _maxSpeed)
        {
            body.AddForce(direction);
        }
    }

    public void CoAccelerate(float _accelerationTime, float _maxSpeed, bool useRotationDirection = false)
    {
        if (accelCoroutine != null)
        {
            StopCoroutine(accelCoroutine);
        }
        accelCoroutine = StartCoroutine(AccelerateCoroutine(_accelerationTime, _maxSpeed, useRotationDirection));
    }
    // 플라잉 패트롤 중지
    public void StopCoAccelerate()
    {
        if (accelCoroutine != null)
        {
            StopCoroutine(accelCoroutine);
            body.linearVelocity = Vector2.zero;
            accelCoroutine = null;
        }
    }
    IEnumerator AccelerateCoroutine(float accelerationTime, float maxSpeed, bool useRotationDirection = false)
    {
        float elapsed = 0f;
        Vector2 direction;

        // 방향 설정 (기존 코드 유지)
        if (useRotationDirection)
        {
            float angle = transform.rotation.eulerAngles.z * Mathf.Deg2Rad;
            direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (transform.localScale.x < 0)
                direction.x *= -1;
        }
        else
        {
            direction = new Vector2(Mathf.Sign(transform.localScale.x), 0f);
        }

        // 질량 고려한 힘 계산
        float mass = body.mass;
        float targetAcceleration = maxSpeed / accelerationTime; // 목표 가속도
        float totalForce = mass * targetAcceleration; // F = ma

        while (elapsed < accelerationTime && body.linearVelocity.magnitude < maxSpeed)
        {
            elapsed += Time.fixedDeltaTime;

            // 현재 속도와 목표 속도의 차이에 따른 힘 조절
            float currentSpeed = body.linearVelocity.magnitude;
            float speedRatio = 1f - (currentSpeed / maxSpeed);

            // 부드러운 가속을 위한 보간
            float t = elapsed / accelerationTime;
            float smoothFactor = Mathf.SmoothStep(0, 1, t);

            // 최종 힘 = 기본 힘 * 속도 비율 * 부드러운 계수
            float forceThisFrame = totalForce * speedRatio * smoothFactor;

            body.AddForce(direction * forceThisFrame, ForceMode2D.Force);

            yield return new WaitForFixedUpdate();
        }
    }

    public void FlyZigzag(float _moveSpeed, float _waveHeight, float _waveSpeed)
    {
        StartCoroutine(ZigzagMove(_moveSpeed, _waveHeight, _waveSpeed));
    }
    IEnumerator ZigzagMove(float moveSpeed, float waveHeight, float waveSpeed)
    {
        float timer = 0f;
        float baseY = body.position.y;
        while (true)
        {
            timer += Time.fixedDeltaTime * waveSpeed;
            float offsetY = Mathf.Sin(timer) * waveHeight;

            // localScale.x 방향에 따라 이동 방향 반전
            float direction = Mathf.Sign(transform.localScale.x);
            float deltaX = direction * moveSpeed * Time.fixedDeltaTime;

            Vector2 newPos = new Vector2(body.position.x + deltaX, baseY + offsetY);
            body.MovePosition(newPos); // 물리 이동

            yield return new WaitForFixedUpdate(); // FixedUpdate 주기와 동기화
        }
    }

    // MovePosition을 쓰는 함수들은 Update계열에서 사용되어야한다
    public void FlyToTarget(Vector2 _target)
    {
        Vector2 targetPos; // 목표 위치
        Vector2 oldPos = gameObject.transform.position;
        targetPos = Vector2.MoveTowards(oldPos, _target, currentSpeed * Time.fixedDeltaTime);
        body.MovePosition(targetPos);
    }
    public void FlyToTartgetAddForce(Transform _target)
    {
        if (!_target || !BibleRuntime.CanPerceive(this,_target)) return;
        StartCoroutine(CoFlyToTargerAddForce(_target));

    }
    public void CoFlyStop()
    {
        StopCoroutine(CoFlyToTargerAddForce(transform));
    }
    public IEnumerator CoFlyToTargerAddForce(Transform _target)
    {
        // A와 B 사이의 거리 계산
        Vector3 targetPos = new Vector3(_target.position.x, _target.position.y + 2f, 0f);
        float distanceToTarget = Vector2.Distance(transform.position, targetPos);
        Vector2 direction = (targetPos - transform.position).normalized;

        float startTime = Time.time;
        while (distanceToTarget >= 2f)
        {
            if (!_target || !BibleRuntime.CanPerceive(this,_target)) yield break;
            // 경과 시간 계산
            float elapsedTime = Time.time - startTime;
            // 지수적으로 증가하는 속도 계산 (minSpeed에서 maxSpeed까지)
            float t = Mathf.Clamp01(elapsedTime / 3f); // 0에서 1로 변환 (시간 기준)
            float currentSpeed = Mathf.Lerp(0f, moveSpeed, Mathf.Exp(t) - 1) / (Mathf.Exp(1) - 1);
            // 해당 방향으로 힘을 가함
            body.AddForce(direction * currentSpeed);
            targetPos = new Vector2(_target.position.x, _target.position.y + 2f);
            distanceToTarget = Vector2.Distance(transform.position, targetPos);
            direction = (targetPos - transform.position).normalized;
            yield return null;
        }
        // B 지점에 가까워졌을 때 오브젝트 정지
        body.linearVelocity = Vector3.zero;
    }

    public void HomingToTarget(Transform _target, float _homingRotate)
    {
        if (!_target || !BibleRuntime.CanPerceive(this,_target)) return;
        Vector2 dir = transform.right;
        Vector2 targetDir = _target.position - transform.position;
        // 바라보는 방향과 타겟 방향 외적
        Vector3 crossVec = Vector3.Cross(dir, targetDir);
        // 상향 벡터와 외적으로 생성한 벡터 내적
        float inner = Vector3.Dot(Vector3.forward, crossVec);
        // 내적이 0보다 크면 오른쪽 0보다 작으면 왼쪽으로 회전
        float addAngle = inner * transform.localScale.x > 0 ? _homingRotate * Time.fixedDeltaTime : -_homingRotate * Time.fixedDeltaTime;
        float saveAngle = addAngle + transform.rotation.eulerAngles.z;
        transform.rotation = Quaternion.Euler(0, 0, saveAngle);
        float moveDirAngle = transform.rotation.eulerAngles.z * Mathf.Deg2Rad;
        Vector2 moveDir = new Vector2(Mathf.Cos(moveDirAngle), Mathf.Sin(moveDirAngle));
        Vector2 movePosition = body.position + (moveDir * currentSpeed * transform.localScale.x) * Time.fixedDeltaTime;
        body.rotation = transform.localScale.x * moveDirAngle;
        body.MovePosition(movePosition);
    }

    // 플라잉 패트롤 시작 (EnemySpecialMove 사용)
    public void StartFlyingPatrol()
    {
        if (!HasValidTarget() || special == null)
            return;

        if (patrolCoroutine != null)
            StopCoroutine(patrolCoroutine);

        isPatrolling = true;
        patrolSessionId++; // 새 세션 시작 → 기존 이동 루틴 즉시 무효화

        lastPlayerHeight = GetPlayerPosition().y;
        UpdatePatrolRandomDistance();
        SetupPatrolPoints(); // patrolStartPoint, patrolEndPoint, currentTarget, isMovingRight 설정

        patrolCoroutine = StartCoroutine(FlyingPatrolRoutine_UsingSpecial(patrolSessionId));
    }
    // 플라잉 패트롤 중지 (즉시/완전 정지)
    public void StopFlyingPatrol()
    {
        isPatrolling = false;
        patrolSessionId++; // 진행 중 코루틴/이동 모두 무효화

        if (patrolCoroutine != null)
        {
            StopCoroutine(patrolCoroutine);
            patrolCoroutine = null;
        }

        // EnemySpecialMove 쪽 이동도 즉시 정지
        special?.StopMove();

        // 병행 이동/가속 루틴 정지(프로젝트에 이미 있던 함수 사용)
        StopCoAccelerate();
        CoFlyStop();

        // 물리 잔류 제거
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }
    // EnemySpecialMove로만 실제 이동을 수행하는 패트롤 루프
    private IEnumerator FlyingPatrolRoutine_UsingSpecial(int sessionId)
    {
        float heightUpdateTimer = 0f;

        while (isPatrolling && sessionId == patrolSessionId)
        {
            if (!HasValidTarget())
            {
                StopFlyingPatrol();
                yield break;
            }

            // 패트롤 높이 주기적 갱신
            heightUpdateTimer += Time.fixedDeltaTime;
            if (heightUpdateTimer >= heightUpdateDelay)
            {
                heightUpdateTimer = 0f;
                UpdatePatrolHeight(); // 내부에서 patrolStart/EndPoint 재계산
            }

            // 현재 타깃으로 포물선 이동 1회 지시 → EnemySpecialMove가 전담
            Vector2 targetPos = currentTarget;
            special.StartMoveToPosition(
                targetPos,
                EnemySpecialMove.MoveType.Parabolic,
                EnemySpecialMove.AccelerationType.Constant,
                moveSpeed,           // EnemyCombat에서 받아온 이동속도 재사용
                false,               // stopOnGround (패트롤은 공중 유지 가정)
                patrolArcHeight,     // 포물선 높이
                false, false         // shakeOnStart/End
            );

            // 도착/중단까지 대기. StopFlyingPatrol() 호출 시 즉시 탈출.
            while (isPatrolling && sessionId == patrolSessionId && special.IsMoving)
                yield return new WaitForFixedUpdate();

            if (!isPatrolling || sessionId != patrolSessionId)
                yield break;

            // 도착 판정 및 다음 타깃 전환
            if (Vector2.Distance(transform.position, currentTarget) < 0.6f)
            {
                SwitchPatrolTarget();
                UpdatePatrolRandomDistance();
            }

            yield return new WaitForFixedUpdate();
        }
    }

    // 패트롤 포인트 설정 (타겟 체크 추가)
    private void SetupPatrolPoints()
    {
        if (!HasValidTarget())
        {
            StopFlyingPatrol();
            return;
        }

        Vector2 playerPos = GetPlayerPosition();
        float targetHeight = Mathf.Max(playerPos.y + heightOffset, lastPlayerHeight + heightOffset);

        patrolStartPoint = new Vector2(playerPos.x - patrolRange, targetHeight);
        patrolEndPoint = new Vector2(playerPos.x + patrolRange, targetHeight);

        // 현재 위치에서 가까운 포인트를 첫 번째 타겟으로 설정
        float distToStart = Vector2.Distance(transform.position, patrolStartPoint);
        float distToEnd = Vector2.Distance(transform.position, patrolEndPoint);

        if (distToStart < distToEnd)
        {
            currentTarget = patrolEndPoint;
            isMovingRight = true;
        }
        else
        {
            currentTarget = patrolStartPoint;
            isMovingRight = false;
        }
    }

    // 패트롤 높이 업데이트 (시차 반영)
    private void UpdatePatrolHeight()
    {
        if (!HasValidTarget())
        {
            StopFlyingPatrol();
            return;
        }

        Vector2 playerPos = GetPlayerPosition();

        // 플레이어 높이가 변했다면 다음 이동시 반영
        if (Mathf.Abs(playerPos.y - lastPlayerHeight) > 1f)
        {
            lastPlayerHeight = playerPos.y;
            SetupPatrolPoints();
        }
    }

    // 패트롤 타겟 전환
    private void SwitchPatrolTarget()
    {
        isMovingRight = !isMovingRight;
        currentTarget = isMovingRight ? patrolEndPoint : patrolStartPoint;

        // 방향 전환
        transform.localScale = new Vector3(isMovingRight ? 1f : -1f, 1f, 1f);
    }
    // 랜덤 거리 업데이트
    private void UpdatePatrolRandomDistance()
    {
        targetDistanceFromPlayer = baseDistanceFromPlayer + Random.Range(-distanceVariation, distanceVariation);
        targetDistanceFromPlayer = Mathf.Max(targetDistanceFromPlayer, 2f); // 최소 거리 보장
    }
    // 플레이어 위치 가져오기 (sightCheck.target 사용)
    public Vector2 GetPlayerPosition()
    {
        if (sightCheck?.target != null)
        {
            return sightCheck.target.transform.position;
        }
        return Vector2.zero;
    }
    // force값 변경
    public void SetForceMagnitude(float force) => blackHole?.SetOriginForceMagnithde(force);
    // 블랙홀 즉시 제어
    public void ActivateBlackHole() => blackHole?.SetBlackHoleActive(true);
    public void DeactivateBlackHole() => blackHole?.SetBlackHoleActive(false);
    // 블랙홀 강도 조절 (0~1)
    public void SetBlackHoleStrength(float strength) => blackHole?.SetBlackHoleStrength(strength);

    // 블랙홀 점진적 변화 (부드러운 켜기/끄기)
    public void FadeInBlackHole(float duration) => blackHole?.SetBlackHoleStrengthOverTime(1f, duration);
    public void FadeOutBlackHole(float duration) => blackHole?.SetBlackHoleStrengthOverTime(0f, duration);
    // 타겟이 있는지 확인
    private bool HasValidTarget()
    {
        return sightCheck?.target != null;
    }
    public void SummonFX()
    {
        effect.PlayFX("Fx_Summon", effect.fxNode, attach: false, inheritFacingX: false);
    }
    public void ShakeCamera()
    {
        if (impulseSource != null)
        {
            impulseSource.GenerateImpulse();
        }
    }
    // 소환 관련 공개 메서드들
    public void SummonEnemies(int dataIndex)
    {
        if (summoner != null)
        {
            summoner.SummonEnemiesByIndex(dataIndex);
        }
    }
    public void SummonEnemiesWithLimit(int dataIndex, int maxTotal)
    {
        if (summoner != null)
        {
            summoner.SummonEnemiesWithLimit(dataIndex, maxTotal);
        }
    }
    public int GetSummonedCount()
    {
        return summoner != null ? summoner.GetSummonedEnemyCount() : 0;
    }

    // CleanUp() 메서드 수정
    public void CleanUp()
    {
        // 소환수들 정리
        if (summoner != null)
        {
            summoner.CleanupSummonedEnemies();
        }
        if (crawler != null)
        {
            crawler.CleanUp();
        }
        // 활성화된 모든 레이저 정리
        foreach (LaserShooter laser in activeLasers)
        {
            if (laser != null)
            {
                laser.ForceStopLaser();
            }
        }
        activeLasers.Clear();
        statsManager.IgnoreDamageSwitch(false);
        animator.Rebind();
        if (groundCheck != null)
        {
            groundCheck.grounded = false;
        }
        if (sightCheck != null)
        {
            sightCheck.targetable = false;
            sightCheck.target = null;
        }
        effect.Init();
        body.gravityScale = initGravity;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        gameObject.transform.eulerAngles = Vector3.zero;
        ResetCurrentSpeed();
        activeSprite.SetActive(false);
        if (isBoss)
        {
            InGameUIManager.Instance.bossUI.ToggleHpBar(false);
            gameObject.SetActive(false);
        }
        else
        {
            ReleaseObject();
        }
    }
}
