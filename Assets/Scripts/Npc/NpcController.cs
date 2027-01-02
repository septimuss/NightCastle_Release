using Asset.Scripts.Manager;
using System.Collections;
using UnityEngine;

public enum NpcCombatState
{
    Inactive,
    Idle,
    FollowEnoch,
    Casting,
    ForcedMove
}

public class NpcController : MonoBehaviour
{
    private static readonly int RunParamHash = Animator.StringToHash("run");
    private static readonly int AttackParamHash = Animator.StringToHash("attack");
    private static readonly int IdleStateHash = Animator.StringToHash("rebacca_idle");
    private static readonly int RunStateHash = Animator.StringToHash("rebecca_run");
    private static readonly int RangeStateHash = Animator.StringToHash("rebacca_range");

    [Header("From Sight : For Check")]
    public Collider2D target;

    [Header("Setting")]
    [SerializeField] public bool autoStart; //자동으로 웨이브 모드 돌입
    [SerializeField] public bool useHpBar;
    [SerializeField] private float hpBarDisplayDelay;
    [SerializeField] private float moveSpeed;
    [SerializeField] private bool pray;

    [Header("Co-op Combat Follow")]
    [SerializeField] private float followStopDistance = 1.8f;
    [SerializeField] private float followResumeDistance = 2.4f;
    [SerializeField] private float followMinSeparation = 1.2f;
    [SerializeField] private float maxLeashDistance = 12f;
    [SerializeField] private float arriveThresholdX = 0.1f;

    [Header("Co-op Combat Bounds (Optional)")]
    [SerializeField] private bool useCombatBounds = false;
    [SerializeField] private float combatBoundsMinX = -20f;
    [SerializeField] private float combatBoundsMaxX = 4f;

    private StatsManager statsManager;
    private Animator animator;
    private FXManager effect;
    private Rigidbody2D rid;
    private BlockCheck blockCheck;
    private NpcSightCollider sightCollider;
    private SpriteRenderer fxCastRenderer;
    private int groundLayerMask;
    [HideInInspector] public NpcCombat combat;

    [HideInInspector] public float moveDir;
    [HideInInspector] public bool startBattle = false;
    private bool dead = false;
    private bool isMove;

    private Coroutine moveCoroutine;
    private int castGeneration;
    private bool castingCancelled;
    private float blockedFollowDir;
    private float blockedFollowCooldownUntil;

    public NpcCombatState CombatState { get; private set; } = NpcCombatState.Inactive;
    public bool IsCasting => CombatState == NpcCombatState.Casting;
    public bool IsForcedMoving => CombatState == NpcCombatState.ForcedMove;
    public bool IsMovingToPosition => moveCoroutine != null;
    public bool IsCastCancelled => castingCancelled;
    public int CastGeneration => castGeneration;
    public float FollowStopDistance => followStopDistance;
    public float FollowResumeDistance => Mathf.Max(followResumeDistance, followStopDistance + 0.2f);
    public float FollowMinSeparation => Mathf.Clamp(followMinSeparation, 0.2f, Mathf.Max(0.2f, followStopDistance - 0.1f));
    public float MaxLeashDistance => Mathf.Max(maxLeashDistance, FollowResumeDistance + 1f);

    private void OnValidate()
    {
        if (followStopDistance < 0.5f) followStopDistance = 0.5f;
        if (followResumeDistance < followStopDistance + 0.2f) followResumeDistance = followStopDistance + 0.5f;
        if (followMinSeparation < 0.2f) followMinSeparation = 0.2f;
        if (followMinSeparation >= followStopDistance) followMinSeparation = Mathf.Max(0.2f, followStopDistance - 0.2f);
        if (maxLeashDistance < followResumeDistance + 1f) maxLeashDistance = followResumeDistance + 1f;
        if (arriveThresholdX < 0.02f) arriveThresholdX = 0.02f;
    }

    private void Awake()
    {
        if (TryGetComponent(out StatsManager _stats))
        {
            statsManager = _stats;
        }
        if (TryGetComponent(out Rigidbody2D _body))
        {
            rid = _body;
        }
        if (TryGetComponent(out BlockCheck _block))
        {
            blockCheck = _block;
        }
        if (transform.childCount > 0)
        {
            Transform visualRoot = transform.GetChild(0);
            if (visualRoot.TryGetComponent(out Animator _animator))
            {
                animator = _animator;
            }
            if (visualRoot.TryGetComponent(out FXManager _effect))
            {
                effect = _effect;
            }
            if (visualRoot.TryGetComponent(out NpcCombat _combat))
            {
                combat = _combat;
            }
            Transform castFxTransform = visualRoot.Find("Fx_Cast");
            if (castFxTransform != null)
            {
                castFxTransform.TryGetComponent(out fxCastRenderer);
            }
        }

        sightCollider = GetComponentInChildren<NpcSightCollider>(true);
        groundLayerMask = LayerMask.GetMask("Ground");
        HideCastVfx();
    }

    private void Start()
    {
        if (pray)
        {
            NPCAnimatorSetBool("pray", true);
        }
        moveDir = Mathf.Approximately(transform.localScale.x, 0f) ? 1f : Mathf.Sign(transform.localScale.x);
    }

    private void OnEnable()
    {
        moveDir = Mathf.Approximately(transform.localScale.x, 0f) ? 1f : Mathf.Sign(transform.localScale.x);
        if (autoStart)
        {
            StartWave();
        }
    }

    private void OnDisable()
    {
        StopMovementCoroutine();
        isMove = false;
        HideCastVfx();
        if (CombatState != NpcCombatState.Inactive)
        {
            CombatState = NpcCombatState.Inactive;
        }
    }

    public void StartWave()
    {
        StartCoroutine(InitializeDelay(hpBarDisplayDelay));
    }

    public void EndWave()
    {
        InGameUIManager.Instance.bossUI.ToggleHpBar(false);
    }

    private IEnumerator InitializeDelay(float _delay)
    {
        yield return new WaitForSecondsRealtime(_delay);
        if (useHpBar)
        {
            InGameUIManager.Instance.bossUI.chp = statsManager.stats.currentHp;
            InGameUIManager.Instance.bossUI.mhp = statsManager.stats.maxHp;
            InGameUIManager.Instance.bossUI.bossName.text = Parser.Instance.FindStringByEnum("NAME_REBECCA");
            InGameUIManager.Instance.bossUI.ToggleHpBar(true);
        }
    }

    private void FixedUpdate()
    {
        Damaged();
        Dead();
        if (isMove && blockCheck != null)
        {
            blockCheck.BlockedCheck();
            blockCheck.CliffCheck();
        }
    }

    private void LateUpdate()
    {
        if (!IsCasting && !IsInRangeAnimation() && fxCastRenderer != null && (fxCastRenderer.enabled || fxCastRenderer.sprite != null))
        {
            HideCastVfx();
        }
    }

    public void SetCombatBounds(float minX, float maxX)
    {
        useCombatBounds = true;
        combatBoundsMinX = Mathf.Min(minX, maxX);
        combatBoundsMaxX = Mathf.Max(minX, maxX);
    }

    public void ClearCombatBounds()
    {
        useCombatBounds = false;
    }

    public void BeginCombat()
    {
        StopMovementCoroutine();
        StopMove();
        castingCancelled = false;
        blockedFollowDir = 0f;
        blockedFollowCooldownUntil = 0f;
        startBattle = true;
        CombatState = NpcCombatState.Idle;
        if (animator != null)
        {
            animator.ResetTrigger(AttackParamHash);
        }
        HideCastVfx();
    }

    public void StopCombatAndCancelCasting()
    {
        startBattle = false;
        target = null;
        sightCollider?.ClearDetectedTargets();
        CancelCasting(forceIdleAnimation: true);
        CombatState = NpcCombatState.Inactive;
    }

    public void CancelCasting(bool forceIdleAnimation = true)
    {
        castingCancelled = true;
        castGeneration++;
        StopMovementCoroutine();
        StopMove();

        if (combat != null)
        {
            combat.StopAllCoroutines();
        }

        if (CombatState == NpcCombatState.Casting || CombatState == NpcCombatState.FollowEnoch)
        {
            CombatState = startBattle ? NpcCombatState.Idle : NpcCombatState.Inactive;
        }

        if (animator != null)
        {
            animator.ResetTrigger(AttackParamHash);
            animator.SetBool(RunParamHash, false);
            if (forceIdleAnimation)
            {
                ForcePlayAnimatorState(IdleStateHash);
            }
        }

        HideCastVfx();
    }

    public void AbortCombatAndMoveTo(Transform targetTransform, float? faceDirOnArrive = null)
    {
        // 1. 전투 AI 정지 및 캐스팅/이동/연출 즉시 정리
        startBattle = false;
        target = null;
        sightCollider?.ClearDetectedTargets();
        CancelCasting(forceIdleAnimation: false);
        CombatState = NpcCombatState.ForcedMove;

        if (targetTransform == null)
        {
            StopMove();
            ForcePlayAnimatorState(IdleStateHash);
            HideCastVfx();
            CombatState = NpcCombatState.Inactive;
            return;
        }

        float dx = targetTransform.position.x - transform.position.x;
        if (Mathf.Abs(dx) <= arriveThresholdX)
        {
            StopMove();
            ForcePlayAnimatorState(IdleStateHash);
            HideCastVfx();
            if (faceDirOnArrive.HasValue)
            {
                SetFacing(faceDirOnArrive.Value);
            }
            CombatState = NpcCombatState.Inactive;
            return;
        }

        // 2. 이동 방향 및 애니메이터 이동 모션 즉시 전환 (Exit Time 대기 없이 진입)
        SetFacing(dx);
        if (animator != null)
        {
            animator.ResetTrigger(AttackParamHash);
            animator.SetBool(RunParamHash, true);
            ForcePlayAnimatorState(RunStateHash);
        }
        HideCastVfx();

        moveCoroutine = StartCoroutine(CoMoveToTargetTransform(targetTransform, faceDirOnArrive));
    }

    public Collider2D GetValidCombatTarget()
    {
        if (sightCollider != null)
        {
            sightCollider.RefreshTarget();
        }

        if (!NpcSightCollider.IsValidEnemy(target))
        {
            target = null;
            return null;
        }

        return target;
    }

    public Transform GetValidFollowTarget()
    {
        if (DataBase.Instance == null || DataBase.Instance.playerController == null)
        {
            return null;
        }

        Transform enochTransform = DataBase.Instance.playerController.transform;
        if (enochTransform == null || !enochTransform.gameObject.activeInHierarchy)
        {
            return null;
        }

        return enochTransform;
    }

    public bool IsBeyondLeashRange(Transform enochTransform)
    {
        if (enochTransform == null) return false;
        return Mathf.Abs(transform.position.x - enochTransform.position.x) > MaxLeashDistance;
    }

    public bool ShouldFollowEnoch(Transform enochTransform)
    {
        if (!startBattle || enochTransform == null) return false;
        if (CombatState == NpcCombatState.Casting || CombatState == NpcCombatState.ForcedMove || CombatState == NpcCombatState.FollowEnoch)
        {
            return false;
        }

        float dx = transform.position.x - enochTransform.position.x;
        float absDx = Mathf.Abs(dx);

        if (absDx > FollowResumeDistance)
        {
            float approachDir = Mathf.Sign(enochTransform.position.x - transform.position.x);
            if (IsFollowDirOnCooldown(approachDir)) return false;
            return true;
        }

        if (absDx < FollowMinSeparation)
        {
            float preferredSide = ChooseSeparationSide(dx, enochTransform);
            float clampedTargetX = ClampCombatX(enochTransform.position.x + preferredSide * FollowStopDistance, enochTransform.position.x);
            float stepDelta = clampedTargetX - transform.position.x;
            if (Mathf.Abs(stepDelta) <= arriveThresholdX)
            {
                return false;
            }
            if (IsFollowDirOnCooldown(Mathf.Sign(stepDelta)))
            {
                return false;
            }
            return true;
        }

        return false;
    }

    public void StartFollowEnoch()
    {
        if (!startBattle || CombatState == NpcCombatState.ForcedMove || CombatState == NpcCombatState.Casting)
        {
            return;
        }

        Transform enochTransform = GetValidFollowTarget();
        if (enochTransform == null)
        {
            StopMove();
            return;
        }

        StopMovementCoroutine();
        CombatState = NpcCombatState.FollowEnoch;
        moveCoroutine = StartCoroutine(CoFollowEnoch());
    }

    public bool TryStartCasting()
    {
        if (!startBattle || CombatState == NpcCombatState.ForcedMove || CombatState == NpcCombatState.Casting)
        {
            return false;
        }

        Collider2D validEnemy = GetValidCombatTarget();
        if (validEnemy == null)
        {
            return false;
        }

        StopMovementCoroutine();
        StopMove();
        SetFacing(validEnemy.transform.position.x - transform.position.x);

        castingCancelled = false;
        castGeneration++;
        CombatState = NpcCombatState.Casting;

        if (animator != null)
        {
            animator.ResetTrigger(AttackParamHash);
            animator.SetTrigger(AttackParamHash);
        }

        return true;
    }

    public void NotifyCastStateEntered()
    {
        if (!startBattle || castingCancelled || CombatState == NpcCombatState.ForcedMove)
        {
            HideCastVfx();
            return;
        }

        CombatState = NpcCombatState.Casting;
    }

    public void NotifyCastStateExited(int generation)
    {
        HideCastVfx();
        if (CombatState == NpcCombatState.Casting && castGeneration == generation)
        {
            CombatState = startBattle ? NpcCombatState.Idle : NpcCombatState.Inactive;
        }
    }

    public bool CanFireCastProjectile(int generation)
    {
        return startBattle
            && !castingCancelled
            && CombatState == NpcCombatState.Casting
            && castGeneration == generation;
    }

    public void HideCastVfx()
    {
        if (fxCastRenderer != null)
        {
            fxCastRenderer.enabled = false;
            fxCastRenderer.sprite = null;
        }
    }

    public void UpdateCombatFacing()
    {
        Collider2D enemy = GetValidCombatTarget();
        if (enemy != null)
        {
            float enemyDx = enemy.transform.position.x - transform.position.x;
            if (Mathf.Abs(enemyDx) > 0.05f)
            {
                SetFacing(enemyDx);
            }
            return;
        }

        Transform enochTransform = GetValidFollowTarget();
        if (enochTransform != null)
        {
            float enochDx = enochTransform.position.x - transform.position.x;
            if (Mathf.Abs(enochDx) > 0.05f)
            {
                SetFacing(enochDx);
            }
        }
    }

    public void SightCheck()
    {
        Collider2D validEnemy = GetValidCombatTarget();
        if (validEnemy != null)
        {
            float dx = validEnemy.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
            {
                SetFacing(dx);
            }
        }
    }

    public void SetFacing(float dir)
    {
        if (Mathf.Approximately(dir, 0f)) return;
        float sign = dir > 0f ? 1f : -1f;
        moveDir = sign;
        Vector3 scale = transform.localScale;
        scale.x = sign;
        transform.localScale = scale;
    }

    public void Move()
    {
        isMove = true;
        if (animator != null)
        {
            animator.SetBool(RunParamHash, true);
        }
        if (rid != null)
        {
            rid.linearVelocity = new Vector2(moveDir * moveSpeed, rid.linearVelocity.y);
        }
    }

    public void StopMove()
    {
        isMove = false;
        if (animator != null)
        {
            animator.SetBool(RunParamHash, false);
        }
        if (rid != null)
        {
            rid.linearVelocity = new Vector2(0f, rid.linearVelocity.y);
        }
    }

    public void Rotation()
    {
        float x = transform.localScale.x;
        if (Mathf.Approximately(x, 0f)) x = 1f;
        moveDir = x * -1f;
        transform.localScale = new Vector3(moveDir, 1f, 1f);
    }

    public void NPCMoveToPosition(Transform _target)
    {
        if (IsCasting || IsInRangeAnimation())
        {
            AbortCombatAndMoveTo(_target);
            return;
        }

        StopMovementCoroutine();
        if (_target == null)
        {
            StopMove();
            return;
        }

        if (!startBattle)
        {
            CombatState = NpcCombatState.ForcedMove;
        }

        moveCoroutine = StartCoroutine(CoMoveToTargetTransform(_target, null));
    }

    private IEnumerator CoFollowEnoch()
    {
        Transform enochTransform = GetValidFollowTarget();
        if (enochTransform == null)
        {
            FinishFollowRoutine();
            yield break;
        }

        float initialDx = transform.position.x - enochTransform.position.x;
        bool separatingFromOverlap = Mathf.Abs(initialDx) < FollowMinSeparation;
        float separateSide = separatingFromOverlap ? ChooseSeparationSide(initialDx, enochTransform) : 0f;

        float elapsed = 0f;
        float stuckTimer = 0f;
        float lastX = transform.position.x;

        while (startBattle && CombatState == NpcCombatState.FollowEnoch)
        {
            enochTransform = GetValidFollowTarget();
            if (enochTransform == null)
            {
                break;
            }

            float selfX = transform.position.x;
            float enochX = enochTransform.position.x;
            float dxFromEnoch = selfX - enochX;
            float absDx = Mathf.Abs(dxFromEnoch);

            float desiredX;
            if (separatingFromOverlap)
            {
                if (absDx >= FollowStopDistance - arriveThresholdX)
                {
                    break;
                }

                desiredX = ClampCombatX(enochX + separateSide * FollowStopDistance, enochX);
                if (Mathf.Abs(desiredX - selfX) <= arriveThresholdX)
                {
                    break;
                }

                // 겹침 회피가 너무 오래 걸리면 무한 이동 방지
                elapsed += Time.deltaTime;
                if (elapsed >= 1.5f)
                {
                    break;
                }
            }
            else
            {
                if (absDx <= FollowStopDistance)
                {
                    break;
                }

                float side = dxFromEnoch >= 0f ? 1f : -1f;
                desiredX = ClampCombatX(enochX + side * FollowStopDistance, enochX);
                if (Mathf.Abs(desiredX - selfX) <= arriveThresholdX)
                {
                    break;
                }
            }

            float moveDelta = desiredX - selfX;
            float desiredDir = Mathf.Sign(moveDelta);
            SetFacing(desiredDir);

            // 현재 진행 방향이 벽/절벽이면 되돌아 이탈하지 않고 제자리 정지
            if (IsDirectionBlockedByEnvironment(desiredDir))
            {
                blockedFollowDir = desiredDir;
                blockedFollowCooldownUntil = Time.time + 0.35f;
                break;
            }

            Move();
            yield return null;

            // 프레임 이동 정체(벽/콜라이더 막힘) 감지
            if (Mathf.Abs(transform.position.x - lastX) < 0.002f)
            {
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= 0.25f)
                {
                    blockedFollowDir = desiredDir;
                    blockedFollowCooldownUntil = Time.time + 0.35f;
                    break;
                }
            }
            else
            {
                stuckTimer = 0f;
                lastX = transform.position.x;
            }
        }

        FinishFollowRoutine();
    }

    private void FinishFollowRoutine()
    {
        StopMove();
        moveCoroutine = null;
        if (CombatState == NpcCombatState.FollowEnoch)
        {
            CombatState = startBattle ? NpcCombatState.Idle : NpcCombatState.Inactive;
        }
        UpdateCombatFacing();
    }

    private IEnumerator CoMoveToTargetTransform(Transform _target, float? faceDirOnArrive)
    {
        if (_target == null)
        {
            FinishForcedMoveRoutine(faceDirOnArrive);
            yield break;
        }

        float prevDx = _target.position.x - transform.position.x;

        while (_target != null)
        {
            float dx = _target.position.x - transform.position.x;
            if (Mathf.Abs(dx) <= arriveThresholdX)
            {
                break;
            }

            // 목표 X를 지나쳐 오버슈트했으면 즉시 정지하여 왕복/이탈 방지
            if (!Mathf.Approximately(prevDx, 0f) && Mathf.Sign(dx) != Mathf.Sign(prevDx))
            {
                break;
            }

            prevDx = dx;
            SetFacing(dx);
            Move();
            yield return null;
        }

        FinishForcedMoveRoutine(faceDirOnArrive);
    }

    private void FinishForcedMoveRoutine(float? faceDirOnArrive)
    {
        StopMove();
        if (IsInRangeAnimation())
        {
            ForcePlayAnimatorState(IdleStateHash);
        }
        HideCastVfx();

        if (faceDirOnArrive.HasValue)
        {
            SetFacing(faceDirOnArrive.Value);
        }

        moveCoroutine = null;
        if (CombatState == NpcCombatState.ForcedMove)
        {
            CombatState = startBattle ? NpcCombatState.Idle : NpcCombatState.Inactive;
        }
    }

    private void StopMovementCoroutine()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }
    }

    private float ChooseSeparationSide(float dxFromEnoch, Transform enochTransform)
    {
        float side;
        if (Mathf.Abs(dxFromEnoch) > 0.05f)
        {
            side = Mathf.Sign(dxFromEnoch);
        }
        else
        {
            float enochFacing = enochTransform != null && !Mathf.Approximately(enochTransform.localScale.x, 0f)
                ? Mathf.Sign(enochTransform.localScale.x)
                : 1f;
            // 에녹의 뒤쪽을 기본 오프셋으로 선택
            side = -enochFacing;
        }

        float enochX = enochTransform.position.x;
        float preferredX = ClampCombatX(enochX + side * FollowStopDistance, enochX);
        if (Mathf.Abs(preferredX - enochX) < FollowMinSeparation || IsDirectionBlockedByEnvironment(side))
        {
            float oppositeSide = -side;
            float oppositeX = ClampCombatX(enochX + oppositeSide * FollowStopDistance, enochX);
            if (Mathf.Abs(oppositeX - enochX) >= Mathf.Abs(preferredX - enochX) && !IsDirectionBlockedByEnvironment(oppositeSide))
            {
                side = oppositeSide;
            }
        }

        return side;
    }

    private float ClampCombatX(float candidateX, float enochX)
    {
        float minLeash = enochX - MaxLeashDistance;
        float maxLeash = enochX + MaxLeashDistance;
        float clamped = Mathf.Clamp(candidateX, minLeash, maxLeash);

        if (useCombatBounds && combatBoundsMaxX > combatBoundsMinX)
        {
            clamped = Mathf.Clamp(clamped, combatBoundsMinX, combatBoundsMaxX);
        }

        return clamped;
    }

    private bool IsFollowDirOnCooldown(float dir)
    {
        if (Time.time >= blockedFollowCooldownUntil) return false;
        return !Mathf.Approximately(blockedFollowDir, 0f) && Mathf.Approximately(Mathf.Sign(dir), Mathf.Sign(blockedFollowDir));
    }

    private bool IsDirectionBlockedByEnvironment(float dir)
    {
        if (Mathf.Approximately(dir, 0f)) return false;
        if (groundLayerMask == 0) return false;

        float sign = dir > 0f ? 1f : -1f;
        Vector2 origin = transform.position;

        // 앞쪽 벽 감지 (캐릭터 콜라이더 폭 0.8f 기준)
        Vector2 wallRayOrigin = new Vector2(origin.x, origin.y + 0.35f);
        RaycastHit2D wallHit = Physics2D.Raycast(wallRayOrigin, Vector2.right * sign, 0.65f, groundLayerMask);
        if (wallHit.collider != null)
        {
            return true;
        }

        // 앞쪽 바닥(절벽) 감지
        Vector2 cliffRayOrigin = new Vector2(origin.x + 0.3f * sign, origin.y + 0.1f);
        RaycastHit2D groundHit = Physics2D.Raycast(cliffRayOrigin, Vector2.down, 0.55f, groundLayerMask);
        if (groundHit.collider == null)
        {
            return true;
        }

        return false;
    }

    private bool IsInRangeAnimation()
    {
        if (animator == null) return false;
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        return stateInfo.shortNameHash == RangeStateHash;
    }

    private void ForcePlayAnimatorState(int stateHash)
    {
        if (animator == null) return;
        if (animator.HasState(0, stateHash))
        {
            animator.Play(stateHash, 0, 0f);
            animator.Update(0f);
        }
    }

    void Damaged()
    {
        if (statsManager.damaged && !dead)
        {
            if (InGameUIManager.Instance.bossUI.gameObject.activeInHierarchy)
            {
                InGameUIManager.Instance.bossUI.chp = statsManager.stats.currentHp;
            }
            effect.PlayHitFX("Fx_Hit");
            statsManager.damaged = false;
        }

    }

    void Dead()
    {
        if (statsManager.stats.currentHp <= 0 && !dead)
        {
            dead = true;
            useHpBar = false;
            StopCombatAndCancelCasting();
            animator.SetTrigger("dead");
            animator.SetBool("special", false);
            statsManager.IgnoreHitSwitch(true);
            InputManager.Instance.SwitchActionMap("UI");
            InGameUIManager.Instance.UISetActive(false);
            InGameUIManager.Instance.waveUI.Unbind();
            WorldTime.WorldTime.Instance.TimeStop();
            StartCoroutine(IDeathSequence());
        }
    }

    IEnumerator IDeathSequence()
    {
        Time.timeScale = 0.25f;
        yield return new WaitForSeconds(GameStateManager.Instance.deathSquenceTime);
        GameStateManager.Instance.activeGameover = true;
        GameStateManager.Instance.activeState.SwitchState();
        InGameUIManager.Instance.bossUI.ToggleHpBar(false);
        Time.timeScale = 1f;
    }

    public void NPCAnimatorSetBool(string parameter, bool active)
    {
        Debug.Log(active);
        animator.SetBool(parameter, active);
    }

    public void NPCAnimatorSetTrigger(string parameter)
    {
        animator.SetTrigger(parameter);
    }

    public void CleanUp()
    {
        StopCombatAndCancelCasting();
        gameObject.SetActive(false);
        statsManager.SetBaseStats(statsManager.charaterId, statsManager.currentLevel);
    }
}
