using Asset.Scripts.Manager;
using Cinemachine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

public class PlayerController : MonoBehaviour
{
    internal bool HasArrivalPhysics { get; private set; }
    internal bool HasEnteredArrivalIdle { get; set; }
    private Animator animator;
    private Rigidbody2D body;
    private PlayerGroundCheck groundCheck;
    private StatsManager statsManager;
    private FXManager fxManager;
    private PlayerCombat combat;
    private BoxCollider2D playerBoxCollider;
    private CapsuleCollider2D playerCapsuleCollider;
    private const int HealTickCount = 10;
    public OrbitProjectile orbit;
    [HideInInspector] public LampController lamp;
    [SerializeField] private CinemachineImpulseSource impulse;
    private float offsetY;
    private float sizeY;

    [Header("Platform ref (auto-bound at runtime)")]
    [SerializeField] private PlatformRef2D platformRef = new PlatformRef2D();
    public GameObject platform;
    private PlatformVelocityProvider2D velocityProvider;
    public InteractionManager trigger;
    [HideInInspector] private bool groundCheckSkip;
    [HideInInspector] public bool inAir;
    [HideInInspector] public bool dashing;
    [HideInInspector] public bool airDashing;
    [HideInInspector] public bool dashDelay;
    [HideInInspector] public bool groundFix;
    [HideInInspector] public bool gravityFix;
    [HideInInspector] public bool addforceEnd;
    [HideInInspector] public bool jumpable;
    [HideInInspector] public bool doubleJumpable;
    [HideInInspector] public bool doubleJumping;
    [HideInInspector] public bool damaged;
    [HideInInspector] public bool dead;
    [HideInInspector] public bool castFinished;
    [HideInInspector] public bool tutorialIgnoreSpCost;
    [HideInInspector] public float gravity;

    public event Action<int> OnBibleAnimationEntered;
    public event Action<int> OnBibleAnimationExited;
    public event Action OnCastingStateExited;
    public event Action<int> OnMagicCastSucceeded;

    public void NotifyBibleAnimationEntered(int magicId) => OnBibleAnimationEntered?.Invoke(magicId);
    public void NotifyBibleAnimationExited(int magicId) => OnBibleAnimationExited?.Invoke(magicId);
    public void NotifyCastingStateExited() => OnCastingStateExited?.Invoke();
    [HideInInspector] public float mass;
    public float castTime;
    public float currentCastTime;
    [HideInInspector] public float dir;
    [HideInInspector] public bool[] castable = new bool[4];

    [Header("Player variant")]
    [SerializeField] public float moveSpeed;
    [SerializeField] public float jumpSpeed;
    [SerializeField] public float doubleJumpSpeed;
    [SerializeField] public float jumpPressLimit;
    [SerializeField] public float groundCheckSkipTime;
    [SerializeField] public float doubleJumpStartTime;
    [SerializeField] public float dashForceX;
    [SerializeField] public float dashForceY;
    [SerializeField] private float ignoreTime;
    [SerializeField] public int dashCost;
    [SerializeField] public GameObject castingBar;
    [SerializeField] public Transform castFXTransform;
    [SerializeField] public string holylayPrefabName;
    [SerializeField] private float flashDuration;
    [SerializeField] private float fadeDuration;
    [SerializeField] private GameObject[] magicIcons;

    [Header("Bow System")]
    public bool isBowMode = false;
    public Animator bowAnimator;
    public Transform bowMuzzle;
    public float maxBowAngle = 45f;
    public float minBowAngle = -45f;
    public float bowAngleSpeed = 90f; // 초당 회전 속도
    [Header("Bow Charge System")]
    public float minBowSpeedX = 5f; // 최소 x축 속도
    public float maxBowSpeedX = 15f; // 최대 x축 속도
    public float maxChargeTime = 2f; // 최대 충전 시간 (초)
    public float bowSpeedY = 10f; // y축 속도 (고정)
    [Header("Bow Slow Motion")]
    public float airBowSlowMotionScale = 0.3f; // 슬로우 모션 강도 (0.3 = 30% 속도)
    public bool enableAirBowSlowMotion = true; // 슬로우 모션 사용 여부
    private float currentBowAngle = 0f;
    [HideInInspector] public bool isAiming = false;
    private bool isBowDelay = false;
    private float defaultBowAngle = 0f; // 기본 각도 (수평)
    private float chargeStartTime; // 충전 시작 시간
    private float currentChargeTime; // 현재 충전 시간
    private bool isSlowMotionActive = false; // 슬로우 모션 상태
    private float originalTimeScale = 1f; // 원래 타임스케일 저장

    [Header("Dash (lock-straight)")]
    [SerializeField] private float dashSpeed = 12f;      // 수평 이동 속도(유닛/초)
    [SerializeField] private float dashDuration = 0.15f; // 대쉬 유지 시간
    [SerializeField] private float dashSkin = 0.01f;     // 충돌면 여유 거리
    [SerializeField] private LayerMask dashBlockMask;    // 대쉬가 막히는 레이어(타일맵/벽 등)

    [Header("Platform Drop-Through (Static One-Way Only)")]
    [SerializeField] private float dropProbeExtraWidth = 0.04f;
    [SerializeField] private float dropProbeHeight = 0.14f;
    [SerializeField] private float dropProbeDepth = 0.10f;
    [SerializeField] private float dropSurfaceTolerance = 0.18f;
    [SerializeField] private float dropInitialVy = 1.5f;
    [SerializeField] private float dropMinIgnoreTime = 0.12f;
    [SerializeField] private float dropMaxIgnoreTime = 0.45f;

    private struct IgnoredDropPlatform
    {
        public Collider2D collider;
        public float startTime;
    }

    private readonly List<IgnoredDropPlatform> activeDropIgnoredPlatforms = new List<IgnoredDropPlatform>(4);
    private readonly List<Collider2D> dropCandidateBuffer = new List<Collider2D>(4);
    private readonly Collider2D[] overlapBuffer = new Collider2D[8];
                                                         
    private bool dashInterruptRequested; // Dash interrupt flag (외부에서 InterruptDash() 호출 시 true)

    [HideInInspector] public float inputmove;
    [HideInInspector] public bool inputdown;
    [HideInInspector] public bool inputattack;
    [HideInInspector] public bool inputmagic;
    [HideInInspector] public bool inputplatform;

    private float dashEndTime;
    private bool dashBlocked;
    private float dashStartY;
    private RigidbodyConstraints2D savedConstraints;

    private IBibleCastDataProvider bibleCastDataProviderOverride;
    private DataBase bibleCastDataBaseOverride;
    private Parser bibleCastParserOverride;
    private Func<BibleCastContext, int, int> bibleCastPowerModifierOverride;
    private RuntimeBibleCastDataProvider defaultBibleCastDataProvider;

    private sealed class RuntimeBibleCastDataProvider : IBibleCastDataProvider
    {
        private readonly PlayerController owner;

        public RuntimeBibleCastDataProvider(PlayerController owner)
        {
            this.owner = owner;
        }

        public int GetBibleLevel(int magicId)
        {
            DataBase db = owner.GetActiveDataBase();
            return db != null ? db.GetBibleLevel(magicId) : BibleAbilityResolver.MinBibleLevel;
        }

        public bool TryGetMagic(int magicId, int level, out Magic magic)
        {
            Parser parser = owner.GetActiveParser();
            if (parser != null &&
                parser.magicsDict != null &&
                parser.magicsDict.TryGetValue((magicId, level), out magic) &&
                magic != null)
            {
                return true;
            }

            magic = null;
            return false;
        }

        public IReadOnlyDictionary<(int magicId, int unlockLevel), BibleAbilityDefinition> GetBibleAbilities()
        {
            Parser parser = owner.GetActiveParser();
            return parser != null ? parser.bibleAbilitiesDict : null;
        }
    }

    private void Awake()
    {
        TryGetComponent(out body);
        TryGetComponent(out groundCheck);
        TryGetComponent(out statsManager);
        TryGetComponent(out playerBoxCollider);
        TryGetComponent(out playerCapsuleCollider);
        TryGetComponent(out lamp);
        if (transform.childCount > 0)
        {
            Transform firstChild = transform.GetChild(0);
            if (firstChild.TryGetComponent(out Animator _animator))
            {
                animator = _animator;
            }
            if (firstChild.TryGetComponent(out FXManager _effect))
            {
                fxManager = _effect;
            }
            if (firstChild.TryGetComponent(out PlayerCombat _combat))
            {
                combat = _combat;
            }
        }
        if (TryGetComponent(out ReviveController _revive))
        {
            DataBase db = GetActiveDataBase();
            if (db != null)
            {
                db.reviveController = _revive;
            }
        }
        // 인스펙터에서 안 넣어도 new로 초기화되어 안전
        if (platformRef == null) platformRef = new PlatformRef2D();
    }

    private void Start()
    {
        offsetY = playerBoxCollider.offset.y;
        sizeY = playerBoxCollider.size.y;
        gravity = body.gravityScale;
        mass = body.mass;
        dir = transform.localScale.x;
        groundFix = true;
        castable = new bool[4];
    }
    private void FixedUpdate()
    {
        if (statsManager.damaged)
        {
            Damaged();
            Dead();
        }
        if (isBowMode && isAiming)
        {
            HandleBowAiming();
        }
        UpdateDropThroughIgnoredPlatforms();
        if (!groundCheckSkip)
        {
            groundCheck.GroundChecking();
            groundCheck.Slope();
        }
        if (groundCheck.grounded)
        {
            if (groundCheck.isSlope)
            {
                GroundFixCheck();
            }
            if (!gravityFix)
            {
                body.gravityScale = gravity;
            }
            inAir = false;
            airDashing = false;
            animator.SetBool("grounded", true);
            if(inputmove != 0 && !inputattack && !damaged)
            {
                animator.SetBool("run", true);
            }
            else
            {
                animator.SetBool("run", false);
            }
        }
        else
        {
            if (dashing && !DataBase.Instance.activateAirDash)
            {
                InterruptDash();
            }
            GravityScaleChange();
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            animator.SetBool("grounded", false);
            animator.SetFloat("vspeed", body.linearVelocity.y);
        }
        SyncSitdownState();
        float platVy = platformRef.GetVy(); // Provider > RB > 0 순으로 반환
        float relVSpeed = body.linearVelocity.y - platVy;

        bool onPlatform = platformRef.HasAny;  // 아래 PlatformRef2D에 추가한 프로퍼티

        animator.SetBool("onPlatform", onPlatform);
        animator.SetFloat("relVSpeed", relVSpeed);
        HasArrivalPhysics = true;
    }

    public void EquipBow(bool bowmode)
    {
        isBowMode = bowmode;
    }

    private void HandleBowAiming()
    {
        // 지상에 착지하면 슬로우 모션 해제
        if (isSlowMotionActive && groundCheck.grounded)
        {
            DeactivateSlowMotion();
        }
        // 충전 시간 업데이트 (슬로우 모션 중이면 unscaledTime 사용)
        currentChargeTime = (isSlowMotionActive ? Time.unscaledTime : Time.time) - chargeStartTime;
        // InputManager에서 상하 입력 상태 확인
        float verticalInput = 0f;

        if (InputManager.Instance.upPressed)
            verticalInput = 1f;
        else if (InputManager.Instance.downPressed)
            verticalInput = -1f;

        // 각도 조절
        if (verticalInput != 0f)
        {
            // 슬로우 모션 중에는 unscaledDeltaTime 사용
            float deltaTime = isSlowMotionActive ? Time.unscaledDeltaTime : Time.deltaTime;
            currentBowAngle += verticalInput * bowAngleSpeed * deltaTime;
            currentBowAngle = Mathf.Clamp(currentBowAngle, minBowAngle, maxBowAngle);

            // muzzle 회전 적용
            if (bowMuzzle != null)
            {
                bowMuzzle.localRotation = Quaternion.Euler(0f, 0f, currentBowAngle);
            }
        }
    }

    public void StartBowAiming()
    {
        if (!damaged && isBowMode && !isBowDelay && !animator.GetBool("sitdown"))
        {
            animator.SetBool("aiming", true);
            bowAnimator.gameObject.SetActive(true);
            isAiming = true;
            currentBowAngle = defaultBowAngle;
            chargeStartTime = Time.time; // 충전 시작 시간 기록

            // 공중에서 활 장전 시 슬로우 모션 활성화
            if (enableAirBowSlowMotion && !groundCheck.grounded)
            {
                ActivateSlowMotion();
            }

            // 조준 UI나 이펙트 활성화
            if (bowMuzzle != null)
            {
                bowMuzzle.localRotation = Quaternion.Euler(0f, 0f, currentBowAngle);
            }
        }
    }

    public void FireBow()
    {
        if (isBowMode && isAiming)
        {
            animator.SetBool("firebow", true);
            bowAnimator.SetTrigger("bow");
            isAiming = false;
            // 슬로우 모션 해제
            DeactivateSlowMotion();
            // 충전 시간 계산
            currentChargeTime = Time.time - chargeStartTime;
            float chargeRatio = Mathf.Clamp01(currentChargeTime / maxChargeTime);

            // 충전 시간에 비례한 x축 속도 계산
            float speedX = Mathf.Lerp(minBowSpeedX, maxBowSpeedX, chargeRatio);

            // 각도를 속도 벡터로 변환
            float angleRad = currentBowAngle * Mathf.Deg2Rad;
            float finalSpeedX = Mathf.Cos(angleRad) * speedX;
            float finalSpeedY = Mathf.Sin(angleRad) * bowSpeedY;

            // 캐릭터 방향 고려
            finalSpeedX *= transform.localScale.x;

            // PlayerCombat의 메서드 호출
            if (TryGetComponent(out BibleRuntime grace)) grace.Reveal("bow");
            combat.FireBowProjectile(dir, finalSpeedX, finalSpeedY);
            isBowDelay = true;
        }
    }
    private void ActivateSlowMotion()
    {
        if (isSlowMotionActive) return;

        originalTimeScale = Time.timeScale;
        Time.timeScale = airBowSlowMotionScale;
        isSlowMotionActive = true;

        // 슬로우 모션 시작 시 chargeStartTime을 unscaledTime으로 다시 설정
        chargeStartTime = Time.unscaledTime;
    }

    private void DeactivateSlowMotion()
    {
        if (!isSlowMotionActive) return;

        Time.timeScale = originalTimeScale;
        isSlowMotionActive = false;
    }

    private void OnDisable()
    {
        RestoreAllDropThroughIgnoredPlatforms();
    }

    // 게임이 종료되거나 오브젝트가 파괴될 때 타임스케일 및 충돌 무시 복구
    private void OnDestroy()
    {
        RestoreAllDropThroughIgnoredPlatforms();
        DeactivateSlowMotion();
    }

    public void BowModeFinish()
    {
        // muzzle을 기본 각도로 복귀
        currentBowAngle = defaultBowAngle;
        if (bowMuzzle != null)
        {
            bowMuzzle.localRotation = Quaternion.Euler(0f, 0f, currentBowAngle);
        }
        bowAnimator.gameObject.SetActive(false);
        animator.SetBool("aiming", false);
        animator.SetBool("firebow", false);
        isBowDelay = false;
        isAiming = false;
        // 슬로우 모션 해제
        DeactivateSlowMotion();
    }
    public bool GetGrounded()
    {
        return groundCheck.grounded;
    }
    public bool GroundCheckSkip
    {
        get { return groundCheckSkip; }
        private set { groundCheckSkip = value; }
    }
    public void GroundCheckSkipSwitch(bool _value)
    {
        groundCheckSkip = _value;
        if (_value)
        {
            groundCheck.grounded = false;
            groundCheck.isSlope = false;
            animator.SetBool("grounded", false);
            StartCoroutine(GroundCheckSkipTimer());
        }
    }

    private IEnumerator GroundCheckSkipTimer()
    {
        yield return new WaitForSeconds(groundCheckSkipTime);
        animator.SetBool("run", false);
        animator.SetBool("downBlock", false);
        groundCheckSkip = false;
        inAir = true;
    }

    private void GravityScaleChange()
    {
        if (!gravityFix)
        {
            body.gravityScale = gravity;
        }
    }
    public void GravityScaleZero(bool _switch)
    {
        if (_switch)
        {
            body.gravityScale = 0f;
            gravityFix = true;
        }
        else
        {
            body.gravityScale = gravity;
            gravityFix = false;
        }
    }

    public bool CheckJumpable()
    {
        bool result;
        // 점프 불가 조건 : 피해모션, 공격입력, 대쉬 딜레이, 캐스팅 모션(jumpable), 활 겨냥. 앉기 모션
        // groundCheckSkip은 점프 시작 직후 재차 점프가 입력되는걸 막는다
        if (damaged || groundCheckSkip || inputattack || dashDelay || !jumpable || isAiming || animator.GetBool("sitdown"))
        {
            result = false;
            return result;
        }
        else
        {
            if (inAir)
            {
                result = false;
                // 성석(stone_03) 2단점프가 있고 현재 1회 점프 중인지 체크
                if (DataBase.Instance.activateDoubleJump && inAir && doubleJumpable)
                {
                    doubleJumpable = false;
                    doubleJumping = true;
                    result = true;
                    return result;
                }
                else
                {
                    return result;
                }
            }
            result = true;
            return result;
        }
    }
    public void JumpStart()
    {
        if (isAiming || isBowDelay)
        {
            BowModeFinish();
        }
        string jump;
        if (doubleJumping)
        {
            jump = "doubleJump";
        }
        else
        {
            jump = "jump";
        }
        animator.SetBool(jump, true);
        groundCheckSkip = true;
        fxManager.PlayFX("Fx_Dust", transform.position, attach: false, facingRef: transform);
        GroundCheckSkipSwitch(true);
        GravityScaleZero(false);
        addforceEnd = false;
        InterruptDash();
        StartCoroutine(JumpAddForce());
        animator.SetBool("downBlock", true);
    }
    IEnumerator JumpAddForce()
    {
        float force;
        if (doubleJumping)
        {
            force = doubleJumpSpeed;
            doubleJumping = false;
        }
        else
        {
            force = jumpSpeed;
        }
        yield return new WaitForFixedUpdate();
        if (damaged)
        {
            addforceEnd = true;
            yield break;
        }
        body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
        body.AddForce(Vector2.up * force, ForceMode2D.Impulse);
        SoundManager.Instance.PlaySound2D("jump", 0f, false, SoundType.SFX);
        addforceEnd = true;
    }

    public bool CheckDashable()
    {
        bool result;
        // 성석(stone_01)이 있는지 체크
        if (DataBase.Instance.activateDash)
        {
            // 지상에 있는지 체크.
            if (groundCheck.grounded)
            {
                result = true;
            }
            else
            {
                // 공중일 경우 성석(stone_06)이 있는지 체크
                if (DataBase.Instance.activateJumpDash)
                {
                    // 만약 이미 공중대쉬중이라면 불가능
                    if (airDashing)
                    {
                        result = false;
                    }
                    else
                    {
                        result = true;
                    }
                }
                else
                {
                    result = false;
                }
            }
        }
        else
        {
            result = false;
        }
        return result;
    }

    public bool EnoughDashCost()
    {
        return DataBase.Instance.EnoughStamina();
    }

    public void DashStart()
    {
        if (EnoughDashCost())
        {
            if (isAiming || isBowDelay)
            {
                BowModeFinish();
            }
            DataBase.Instance.ConsumeStamina(1); // 스테미너 포인트 1개 소모
            fxManager.PlayFX("Fx_DashSmoke", transform.position, attach: false, facingRef: transform);
            statsManager.IgnoreDamageSwitch(true);
            statsManager.IgnoreHitSwitch(true);
            if (DataBase.Instance.activateAirDash)
            {
                GravityScaleZero(true);
            }
            float direct = Mathf.Sign(dir);
            fxManager.DashFX(true, direct);
            SoundManager.Instance.PlaySound2D("dash", 0f, false, SoundType.SFX);
            dashInterruptRequested = false; // 인터럽트 플래그 리셋
            StartCoroutine(DashRoutine());
        }
    }
    private IEnumerator DashRoutine()
    {
        yield return new WaitForFixedUpdate();

        // 공통: 수평 직진만. 기존 속도 정리
        body.linearVelocity = Vector2.zero;

        // Y 고정 & 중력 0
        savedConstraints = body.constraints;
        dashStartY = body.position.y;
        body.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
        GravityScaleZero(true);  // 기존 함수 재사용

        dashing = true;
        airDashing = !groundCheck.grounded;
        // 무빙플랫폼 위에서 대쉬를 시작하면, 해당 플랫폼의 상승을 멈추도록 플래그 설정
        if (platform != null)
        {
            var movingPlatform = platform.GetComponent<MovingPlatform>();
            if (movingPlatform != null)
            {
                movingPlatform.SetPlayerDashingOnPlatform(true);
            }
        }
        dashBlocked = false;
        dashEndTime = Time.time + dashDuration;

        // 충돌 결과 버퍼(최대 2~4면 충분)
        RaycastHit2D[] hits = new RaycastHit2D[2];
        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = dashBlockMask,
            useTriggers = false
        };

        float dirX = Mathf.Sign(transform.localScale.x); // localScale.x 기준

        // 대쉬 루프: 시간만큼 반복
        while (Time.time < dashEndTime)
        {
            // 외부 중단 요청 시 즉시 종료
            if (dashInterruptRequested) break;
            // 항상 높이 유지(플랫폼이 올라가도, 경사여도 Y 고정)
            var p = body.position;
            p.y = dashStartY;
            body.position = p;

            if (!dashBlocked)
            {
                float moveDist = dashSpeed * Time.fixedDeltaTime;
                // 전방 캐스트로 충돌 예측
                int hitCount = body.Cast(new Vector2(dirX, 0f), filter, hits, moveDist + dashSkin);

                if (hitCount > 0)
                {
                    // 가장 가까운 히트까지 붙여놓고 멈춘다
                    float dist = hits[0].distance;
                    float step = Mathf.Max(dist - dashSkin, 0f);
                    body.MovePosition(body.position + new Vector2(dirX * step, 0f));

                    // 그 자리에서 대쉬 타이머만 소모(더 이상 전진하지 않음)
                    dashBlocked = true;
                    body.linearVelocity = Vector2.zero;
                }
                else
                {
                    // 충돌 없으면 수평 전진
                    body.MovePosition(body.position + new Vector2(dirX * moveDist, 0f));
                }
            }

            yield return new WaitForFixedUpdate();
        }

        DashEnd_Strict();
    }
    private void DashEnd_Strict()
    {
        dashing = false;
        airDashing = false;
        // 대쉬 종료 시, 플랫폼에 대쉬 플래그 해제 통보
        if (platform != null)
        {
            var movingPlatform = platform.GetComponent<MovingPlatform>();
            if (movingPlatform != null)
            {
                movingPlatform.SetPlayerDashingOnPlatform(false);
            }
        }
        // FX/무적 복구(기존 DashEnd와 동일 동작)
        statsManager.IgnoreDamageSwitch(false);
        statsManager.IgnoreHitSwitch(false);
        fxManager.DashFX(false, 0f);

        // 물리 복구
        GravityScaleZero(false);
        body.constraints = savedConstraints;
        body.linearVelocity = Vector2.zero;
    }
    public void InterruptDash()
    {
        if (!dashing) return;
        dashInterruptRequested = true;
    }
    IEnumerator DashAddForce()
    {
        yield return new WaitForFixedUpdate();
        body.linearVelocity = new Vector2(0f, 0f);
        float direct = Mathf.Sign(dir);
        body.AddForce(new Vector2(dashForceX * direct, 0f), ForceMode2D.Force);
        dashing = true;
        if (!groundCheck.grounded)
        {
            airDashing = true;
        }
    }
    public void DashEnd()
    {
        statsManager.IgnoreDamageSwitch(false);
        statsManager.IgnoreHitSwitch(false);
        GravityScaleZero(false);
        fxManager.DashFX(false, 0f);
        body.linearVelocity = new Vector2(0f, 0f);
    }

    public void Rotation()
    {
        if(inputmove != 0f)
        {
            dir = Mathf.Sign(inputmove);
            transform.localScale = new Vector2(dir, 1f);
        }
    }

    public void BoxColliderModifier(float _modifier)
    {
        float _offsetY = offsetY * _modifier;
        float _sizeY = sizeY * _modifier;
        playerBoxCollider.offset = new Vector2(playerBoxCollider.offset.x, _offsetY);
        playerBoxCollider.size = new Vector2(playerBoxCollider.size.x, _sizeY);
    }

    public void Damaged()
    {
        if (TryGetComponent(out BibleRuntime b)) b.Cancel();
        CancelHolyPathPreview();
        statsManager.IgnoreHitSwitch(true);
        if (isAiming || isBowDelay)
        {
            BowModeFinish();
        }
        statsManager.damaged = false;
        animator.SetTrigger("damaged");
        animator.SetTrigger("Immotal");
        if (impulse != null) impulse.GenerateImpulse();
        body.linearVelocity = Vector2.zero;
        if (!groundCheck.grounded)
        {
            Vector2 airDir = new Vector2(-transform.localScale.x, 1f).normalized;
            body.AddForce(airDir * 5f, ForceMode2D.Impulse);
            animator.SetTrigger("knockback");
        }
        else if (statsManager.knockbackPowerX > 0f || statsManager.knockbackPowerY > 0f)
        {
            GroundCheckSkipSwitch(true);
            // 넉백 시 코루틴으로 constraints 해제 후 AddForce 적용
            StartCoroutine(ApplyKnockback());
            animator.SetTrigger("knockback");
        }
        fxManager.PlayHitFX("Fx_Hit");
    }

    private IEnumerator ApplyKnockback()
    {
        // constraints 해제
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        // 한 프레임 대기하여 물리 시스템이 변경사항을 반영하도록 함
        yield return new WaitForFixedUpdate();

        // 넉백 힘 적용
        Vector2 force = new Vector2(statsManager.knockbackDirection.x * statsManager.knockbackPowerX,
                         statsManager.knockbackPowerY);
        body.AddForce(force, ForceMode2D.Impulse);
    }

    private void Dead()
    {
        if (statsManager.stats.currentHp <= 0 && !dead)
        {
            if (isAiming || isBowDelay)
            {
                BowModeFinish();
            }
            // 부활 체크
            if (DataBase.Instance.TryRevive())
            {
                // 부활 처리
                statsManager.stats.currentHp = 1;
                DataBase.Instance.playerStats.currentHp = 1;

                // 부활 이펙트 (선택사항)
                fxManager.PlayHitFX("Fx_Hit");

                // 무적 시간 부여
                statsManager.IgnoreDamageSwitch(true);
                StartCoroutine(ReviveInvincibility());

                return;
            }

            // 기존 사망 처리 로직
            InputManager.Instance.SwitchActionMap("UI");
            damaged = false;
            dead = true;
            if (TryGetComponent(out BibleRuntime bibleRuntime)) bibleRuntime.Clear();
            DataBase.Instance.ClearPrayerAndSacrifice();
            playerBoxCollider.enabled = false;
            statsManager.IgnoreHitSwitch(true);
            statsManager.SwitchResenSP(false);
            body.linearVelocity = new Vector2(0f, 0f);
            DataBase.Instance.isPlayerDead = true;
            DataBase.Instance.staminaManager.SwitchStaminaRegen(false);
            InGameUIManager.Instance.UISetActive(false);
            InGameUIManager.Instance.waveUI.Unbind(hide: true);
            WorldTime.WorldTime.Instance.TimeStop();
            animator.SetBool("dead", true);
            StartCoroutine(IDeathSequence());
        }
    }
    // 부활 후 무적 시간
    private IEnumerator ReviveInvincibility()
    {
        yield return new WaitForSeconds(2f); // 2초 무적
        statsManager.IgnoreDamageSwitch(false);
    }

    IEnumerator IDeathSequence()
    {
        Time.timeScale = 0.25f;
        yield return new WaitForSeconds(GameStateManager.Instance.deathSquenceTime);
        GameStateManager.Instance.activeGameover = true;
        GameStateManager.Instance.activeState.SwitchState();
        Time.timeScale = 1f;
    }

    public void ChangeVelocity(float _multiply)
    {
        body.linearVelocity = new Vector2(gameObject.transform.localScale.x * moveSpeed * _multiply, 0f);
    }

    public void SetBibleCastOverrides(
        IBibleCastDataProvider dataProvider = null,
        DataBase dataBaseOverride = null,
        Parser parserOverride = null,
        Func<BibleCastContext, int, int> powerModifier = null)
    {
        bibleCastDataProviderOverride = dataProvider;
        bibleCastDataBaseOverride = dataBaseOverride;
        bibleCastParserOverride = parserOverride;
        bibleCastPowerModifierOverride = powerModifier;
    }

    public void ResetBibleCastOverrides()
    {
        bibleCastDataProviderOverride = null;
        bibleCastDataBaseOverride = null;
        bibleCastParserOverride = null;
        bibleCastPowerModifierOverride = null;
    }

    public void BindBibleCastComponents(
        StatsManager stats = null,
        PlayerCombat playerCombat = null,
        FXManager fx = null,
        OrbitProjectile orbitProjectile = null,
        GameObject castingBarObject = null,
        GameObject[] iconObjects = null)
    {
        if (stats != null) statsManager = stats;
        if (playerCombat != null) combat = playerCombat;
        if (fx != null) fxManager = fx;
        if (orbitProjectile != null) orbit = orbitProjectile;
        if (castingBarObject != null) castingBar = castingBarObject;
        if (iconObjects != null) magicIcons = iconObjects;
    }

    private DataBase GetActiveDataBase()
    {
        return bibleCastDataBaseOverride != null ? bibleCastDataBaseOverride : DataBase.Instance;
    }

    private Parser GetActiveParser()
    {
        return bibleCastParserOverride != null ? bibleCastParserOverride : Parser.Instance;
    }

    private EffectManager GetActiveEffectManager()
    {
        DataBase db = GetActiveDataBase();
        return db != null ? db.effectManager : null;
    }

    private IBibleCastDataProvider GetDefaultBibleCastDataProvider()
    {
        if (defaultBibleCastDataProvider == null)
        {
            defaultBibleCastDataProvider = new RuntimeBibleCastDataProvider(this);
        }

        return defaultBibleCastDataProvider;
    }

    private static bool IsSupportedBibleMagicType(EMagicType magicType)
    {
        switch (magicType)
        {
            case EMagicType.holyray:
            case EMagicType.heal:
            case EMagicType.megido:
            case EMagicType.barrier:
            case EMagicType.shield:
            case EMagicType.grace:
            case EMagicType.spirit:
            case EMagicType.judgment:
            case EMagicType.bounce:
            case EMagicType.enhance:
                return true;
            default:
                return false;
        }
    }

    private bool HasEnoughSpForCast(int cost)
    {
        if (tutorialIgnoreSpCost)
        {
            return true;
        }

        return statsManager != null && cost < statsManager.stats.currentSp;
    }

    private bool HasBlockingDuplicateBibleEffect(EMagicType magicType)
    {
        if (magicType == EMagicType.bounce) return holyPath && holyPath.IsFlashing;
        if (magicType == EMagicType.judgment) return TryGetComponent(out BibleRuntime b) && b.Judging;
        EffectManager effectManager = GetActiveEffectManager();
        if (effectManager == null)
        {
            return false;
        }

        switch (magicType)
        {
            case EMagicType.heal:
                return effectManager.HasEffect(EffectType.Heal);
            case EMagicType.enhance:
                return effectManager.HasEffect(EffectType.RiskBoost);
            default:
                return false;
        }
    }

    private bool HasRequiredBibleExecutionComponents(EMagicType magicType)
    {
        switch (magicType)
        {
            case EMagicType.holyray:
            case EMagicType.megido:
                return combat != null && statsManager != null;
            case EMagicType.shield:
            case EMagicType.grace:
            case EMagicType.spirit:
            case EMagicType.judgment:
                return statsManager != null && BibleRuntime.Get(this);
            case EMagicType.bounce:
                return statsManager != null;
            case EMagicType.barrier:
                return orbit != null && statsManager != null;
            case EMagicType.heal:
            case EMagicType.enhance:
                return GetActiveDataBase() != null && GetActiveEffectManager() != null;
            default:
                return false;
        }
    }

    private int ResolveEffectiveMagicPower(BibleCastContext context, int basePower)
    {
        if (bibleCastPowerModifierOverride != null)
        {
            return bibleCastPowerModifierOverride(context, basePower);
        }

        return basePower;
    }

    private static void ConfigureSpawnedBibleProjectile(
        ProjectileController projectile,
        BibleCastContext context,
        int basePower)
    {
        if (projectile == null)
        {
            return;
        }

        projectile.ConfigureBibleCast(context, basePower);
    }

    public bool TryBuildBibleCastContext(int magicId, out BibleCastContext context)
    {
        IBibleCastDataProvider provider = bibleCastDataProviderOverride ?? GetDefaultBibleCastDataProvider();
        return BibleAbilityResolver.TryBuildBibleCastContext(magicId, provider, out context);
    }

    public bool CanCastBibleForIcon(BibleCastContext context)
    {
        if (context == null)
        {
            return false;
        }

        if ((context.MagicType == EMagicType.shield || context.MagicType == EMagicType.grace ||
            context.MagicType == EMagicType.spirit || context.MagicType == EMagicType.judgment) &&
            !BibleRuntime.NewId(context.MagicId)) return false;
        if (BibleRuntime.NewId(context.MagicId) && (!statsManager || !BibleRuntime.Get(this).Ready(context))) return false;
        return IsSupportedBibleMagicType(context.MagicType) &&
               HasEnoughSpForCast(context.Cost) &&
               !HasBlockingDuplicateBibleEffect(context.MagicType);
    }

    public bool CanCastBible(BibleCastContext context)
    {
        if (!CanCastBibleForIcon(context))
        {
            return false;
        }

        return HasRequiredBibleExecutionComponents(context.MagicType);
    }

    private HolyPathBeam holyPath;

    private HolyPathBeam GetHolyPath()
    {
        if (!holyPath && !TryGetComponent(out holyPath))
            holyPath = gameObject.AddComponent<HolyPathBeam>();
        return holyPath;
    }

    private bool HasHolyPathEquipped()
    {
        DataBase db = GetActiveDataBase();
        if (db == null || db.currentMagic == null) return false;
        foreach (Magic slot in db.currentMagic)
        {
            if (slot != null && slot.magicId == HolyPathBeam.Id &&
                !string.IsNullOrEmpty(slot.magicName)) return true;
        }
        return false;
    }

    // Called when the selected Holy Path animation starts.
    public void BeginHolyPathPreview()
    {
        CancelHolyPathPreview();
        if (dead || damaged || !isActiveAndEnabled || !HasHolyPathEquipped()) return;
        if (!TryBuildBibleCastContext(HolyPathBeam.Id, out BibleCastContext context) ||
            context.MagicType != EMagicType.bounce || !CanCastBible(context)) return;
        GetHolyPath().BeginPreview(context);
    }

    public void CancelHolyPathPreview()
    {
        if (holyPath) holyPath.CancelPreview();
    }

    public void ReleaseHolyPath()
    {
        if (!holyPath || !holyPath.IsPreviewing) return;
        if (dead || damaged || !HasHolyPathEquipped() || !TryMagicCast(HolyPathBeam.Id))
            CancelHolyPathPreview();
    }

    public void CastingBarSwitch(bool _switch)
    {
        if (castingBar == null)
        {
            return;
        }

        castingBar.SetActive(_switch);
        if (statsManager != null)
        {
            statsManager.SwitchResenSP(!_switch);
        }

        DataBase db = GetActiveDataBase();
        if (db == null || db.currentMagic == null)
        {
            return;
        }

        if (castable == null || castable.Length != db.currentMagic.Length)
        {
            castable = new bool[db.currentMagic.Length];
        }

        for (int i = 0; i < db.currentMagic.Length; i++)
        {
            Magic slotMagic = db.currentMagic[i];
            bool hasMagic = slotMagic != null && !string.IsNullOrEmpty(slotMagic.magicName);
            bool hasIcon = magicIcons != null && i < magicIcons.Length && magicIcons[i] != null;

            if (hasMagic)
            {
                if (hasIcon)
                {
                    magicIcons[i].SetActive(true);
                }

                bool canCast;
                if (slotMagic.magicId > 0 && TryBuildBibleCastContext(slotMagic.magicId, out BibleCastContext context))
                {
                    canCast = CanCastBibleForIcon(context);
                }
                else
                {
                    canCast = IsSupportedBibleMagicType(slotMagic.magicType) &&
                              HasEnoughSpForCast(slotMagic.cost) &&
                              !HasBlockingDuplicateBibleEffect(slotMagic.magicType);
                }

                if (canCast)
                {
                    ShowCastableMagic(i);
                    castable[i] = true;
                }
                else
                {
                    ShowUnableCastMagic(i);
                    castable[i] = false;
                }
            }
            else
            {
                if (hasIcon)
                {
                    magicIcons[i].SetActive(false);
                }
                castable[i] = false;
            }
        }
    }

    public bool IsDirectionReady(int slot)
    {
        var db = GetActiveDataBase();
        if (db == null || db.currentMagic == null || slot < 0 || slot >= db.currentMagic.Length) return false;
        var m = db.currentMagic[slot];
        if (m == null || !BibleRuntime.NewId(m.magicId)) return castable[slot];
        return castable[slot] = TryBuildBibleCastContext(m.magicId, out var ctx) && CanCastBible(ctx);
    }

    public void CheckCastableMagic()
    {
        castFinished = true;
    }

    private void SetMagicIconVisual(int _slot, Color32 color)
    {
        if (magicIcons == null || _slot < 0 || _slot >= magicIcons.Length || magicIcons[_slot] == null)
        {
            return;
        }

        if (magicIcons[_slot].TryGetComponent(out Image _image))
        {
            DataBase db = GetActiveDataBase();
            Parser parser = GetActiveParser();
            if (db != null &&
                db.equippedBible != null &&
                _slot < db.equippedBible.Length &&
                db.equippedBible[_slot] != null &&
                !string.IsNullOrEmpty(db.equippedBible[_slot].itemSprite) &&
                parser != null &&
                parser.itemSprites != null)
            {
                _image.sprite = parser.GetSprite(db.equippedBible[_slot].itemSprite, parser.itemSprites);
            }

            _image.color = color;
        }
    }

    private void ShowCastableMagic(int _slot)
    {
        SetMagicIconVisual(_slot, new Color32(255, 255, 255, 255));
    }

    private void ShowUnableCastMagic(int _slot)
    {
        SetMagicIconVisual(_slot, new Color32(125, 125, 125, 255));
    }

    public void MagicCast(int _id)
    {
        TryMagicCast(_id);
    }

    public bool TryMagicCast(int _id)
    {
        if (!TryBuildBibleCastContext(_id, out BibleCastContext context))
        {
            return false;
        }

        if (!CanCastBible(context))
        {
            return false;
        }

        if (!TryApplyBible(context))
        {
            return false;
        }

        DataBase db = GetActiveDataBase();
        if (db != null)
        {
            db.CalculateCurrentSp(-context.Cost);
        }

        OnMagicCastSucceeded?.Invoke(_id);
        return true;
    }

    public bool TryApplyBible(BibleCastContext context)
    {
        if (context == null || !IsSupportedBibleMagicType(context.MagicType))
        {
            return false;
        }

        if (HasBlockingDuplicateBibleEffect(context.MagicType))
        {
            return false;
        }

        switch (context.MagicType)
        {
            case EMagicType.shield:
            case EMagicType.grace:
            case EMagicType.spirit:
            case EMagicType.judgment:
                return statsManager && BibleRuntime.Get(this).Apply(context, statsManager.stats.mp, ResolveEffectiveMagicPower);
            case EMagicType.holyray:
            {
                if (combat == null || statsManager == null)
                {
                    return false;
                }

                // 마법 데미지는 MP를 추종
                int baseDamage = Mathf.RoundToInt(context.DamageRatio * statsManager.stats.mp);
                int holyrayDamage = ResolveEffectiveMagicPower(context, baseDamage);
                Vector2 spawnPosition = animator != null && animator.transform.parent != null
                    ? (Vector2)animator.transform.parent.position
                    : (Vector2)transform.position;

                combat.SinglePositionAttack(
                    holyrayDamage,
                    holylayPrefabName,
                    0,
                    spawnPosition,
                    null,
                    null,
                    projectile => ConfigureSpawnedBibleProjectile(projectile, context, holyrayDamage));
                return true;
            }

            case EMagicType.heal:
            {
                DataBase db = GetActiveDataBase();
                EffectManager effectManager = db != null ? db.effectManager : null;
                if (db == null || effectManager == null || effectManager.HasEffect(EffectType.Heal))
                {
                    return false;
                }

                // Snapshot both amounts. Instant healing never consumes the 30% periodic budget.
                int maxHp = db.playerStats.maxHp;
                int totalHeal = Mathf.RoundToInt(maxHp * (context.HpRecovery / 100f));
                int healPerTick = totalHeal / HealTickCount;
                int extraTicks = totalHeal % HealTickCount;
                int tickIndex = 0;
                context.TryGetValue(BibleAbilityEffectKey.InstantHealRatio, out float instantRatio);
                int instantHeal = Mathf.RoundToInt(maxHp * instantRatio);
                float healTickInterval = Mathf.Max(0.01f, context.Tick);
                float healDuration = healTickInterval * HealTickCount;

                var prayerView = NCVfxStatus.Begin(this, effectManager, 26, instantRatio);
                GameObject legacyRegen = null;
                if (!prayerView && fxManager != null)
                {
                    fxManager.PlayFX("Fx_Heal", transform.position, attach: true);
                }

                effectManager.AddEffect(new StatusEffect(
                    EffectType.Heal,
                    healDuration,
                    healTickInterval,
                    () =>
                    {
                        if (instantHeal > 0) db.CalculateCurrentHp(instantHeal);
                        if (!prayerView && fxManager != null)
                        {
                            legacyRegen = fxManager.CreateParticle("Regene", fxManager.fxNode, attach: true);
                        }
                    },
                    () =>
                    {
                        int amount = healPerTick + (tickIndex++ < extraTicks ? 1 : 0);
                        int priorHp = db.playerStats.currentHp;
                        if (amount > 0 && db.playerStats.currentHp > 0) db.CalculateCurrentHp(amount);
                        if (prayerView && db.playerStats.currentHp > priorHp)
                            prayerView.HealTick(tickIndex == HealTickCount);
                    },
                    () =>
                    {
                        if (prayerView) prayerView.EndHeal(tickIndex >= HealTickCount);
                        RegeneClear(legacyRegen);
                    },
                    scheduledTicks: HealTickCount));
                return true;
            }

            case EMagicType.megido:
            {
                if (combat == null || statsManager == null)
                {
                    return false;
                }

                int baseDamage = Mathf.RoundToInt(context.DamageRatio * statsManager.stats.mp);
                int megidoDamage = ResolveEffectiveMagicPower(context, baseDamage);
                Action<ProjectileController> configureProjectile =
                    projectile => ConfigureSpawnedBibleProjectile(projectile, context, megidoDamage);

                combat.RangeAttack(1, megidoDamage, dir, 1f, 0f, configureProjectile);
                combat.RangeAttack(2, megidoDamage, dir * -1, 1f, 0f, configureProjectile);
                return true;
            }

            case EMagicType.barrier:
            {
                if (orbit == null || statsManager == null)
                {
                    return false;
                }

                int baseDamage = Mathf.RoundToInt(context.DamageRatio * statsManager.stats.mp);
                int barrierDamage = ResolveEffectiveMagicPower(context, baseDamage);
                return orbit.TryActiveBarrier(
                    barrierDamage,
                    projectile => ConfigureSpawnedBibleProjectile(projectile, context, barrierDamage));
            }

            case EMagicType.bounce:
            {
                if (context.MagicId != HolyPathBeam.Id || statsManager == null || dead) return false;
                int baseDamage = Mathf.RoundToInt(context.DamageRatio * statsManager.stats.mp);
                return holyPath && holyPath.Fire(context, ResolveEffectiveMagicPower(context, baseDamage));
            }
            case EMagicType.enhance:
            {
                DataBase db = GetActiveDataBase();
                EffectManager effectManager = db != null ? db.effectManager : null;
                if (db == null || effectManager == null || effectManager.HasEffect(EffectType.RiskBoost))
                {
                    return false;
                }

                context.TryGetValue(BibleAbilityEffectKey.RiskMpRatio, out float mpRatio);
                float duration = context.Duration;
                float tick = context.Tick;

                var riskView = NCVfxStatus.Begin(this, effectManager, 30, mpRatio);
                double riskStart = Time.timeAsDouble;
                if (!riskView && fxManager != null)
                {
                    fxManager.PlayFX("Fx_Exile", transform.position, attach: true);
                }

                effectManager.AddEffect(new StatusEffect(
                    EffectType.RiskBoost,
                    duration,
                    tick,
                    () => db.BeginSacrifice(context.AtkRatio, context.DefRatio, mpRatio),
                    null,
                    () =>
                    {
                        db.EndSacrifice();
                        if (riskView) riskView.EndRisk(Time.timeAsDouble - riskStart + .04 >= duration);
                    }));
                return true;
            }

            default:
                return false;
        }
    }

    private void RegeneClear(GameObject legacyRegen)
    {
        if (InGameUIManager.HasInstance && InGameUIManager.Instance != null)
        {
            InGameUIManager.Instance.ShowRegeneIcon(false);
        }

        if (legacyRegen && legacyRegen.activeSelf && fxManager && fxManager.fxNode &&
            legacyRegen.transform.parent == fxManager.fxNode)
        {
            // Release only the legacy prayer. Preserve unrelated FX and dash trails.
            if (legacyRegen.TryGetComponent(out PoolAble pool) && pool.Pool != null)
                pool.ReleaseObject();
            else legacyRegen.SetActive(false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            platform = collision.gameObject;
            platformRef.BindFromCollider(collision.collider);
        }
    }
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            if (platform == collision.gameObject)
            {
                platform = null;
                platformRef.Clear();
            }
        }
    }

    public bool TryDropThroughPlatform()
    {
        if (dead || damaged || dashing || airDashing || isAiming || isBowDelay || inputattack || castFinished)
        {
            return false;
        }
        if (animator != null && animator.GetBool("cast"))
        {
            return false;
        }
        if (groundCheck == null || !groundCheck.grounded)
        {
            return false;
        }

        bool isSitting = (animator != null && animator.GetBool("sitdown"))
            || (InputManager.HasInstance && InputManager.Instance != null && InputManager.Instance.downPressed && inputmove == 0f);
        if (!isSitting)
        {
            return false;
        }

        CollectStaticDropThroughPlatforms(dropCandidateBuffer);
        if (dropCandidateBuffer.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < dropCandidateBuffer.Count; i++)
        {
            RegisterDropThroughIgnore(dropCandidateBuffer[i]);
        }

        inputplatform = false;
        platform = null;
        platformRef.Clear();
        groundCheck.grounded = false;
        groundCheck.isSlope = false;
        if (groundCheck.platformRef != null)
        {
            groundCheck.platformRef.Clear();
        }
        inAir = true;

        GravityScaleZero(false);
        float nextVy = -Mathf.Max(0.6f, dropInitialVy);
        if (body != null)
        {
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.WakeUp();
            nextVy = Mathf.Min(body.linearVelocity.y, nextVy);
            body.linearVelocity = new Vector2(body.linearVelocity.x, nextVy);
        }

        if (animator != null)
        {
            animator.SetBool("grounded", false);
            animator.SetBool("onPlatform", false);
            animator.SetBool("run", false);
            animator.SetBool("downBlock", false);
            animator.SetFloat("vspeed", nextVy);
            animator.SetFloat("relVSpeed", nextVy);
        }

        return true;
    }

    private void CollectStaticDropThroughPlatforms(List<Collider2D> results)
    {
        results.Clear();
        if (playerCapsuleCollider == null && playerBoxCollider == null)
        {
            return;
        }

        Bounds footBounds = playerCapsuleCollider != null ? playerCapsuleCollider.bounds : playerBoxCollider.bounds;
        Vector2 center = new Vector2(footBounds.center.x, footBounds.min.y - dropProbeDepth * 0.5f);
        Vector2 size = new Vector2(footBounds.size.x + dropProbeExtraWidth, dropProbeHeight + dropProbeDepth);

        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = LayerMask.GetMask("Ground"),
            useTriggers = false
        };

        int hitCount = Physics2D.OverlapBox(center, size, 0f, filter, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null || !col.enabled || col.isTrigger)
            {
                continue;
            }
            if (!col.CompareTag("Platform"))
            {
                continue;
            }
            if (col.GetComponentInParent<MovingPlatform>() != null
                || col.GetComponentInParent<PlatformVelocityProvider2D>() != null)
            {
                continue;
            }
            if (!col.usedByEffector)
            {
                continue;
            }
            PlatformEffector2D effector = col.GetComponentInParent<PlatformEffector2D>();
            if (effector == null || !effector.useOneWay)
            {
                continue;
            }
            if (col.bounds.max.y > footBounds.min.y + dropSurfaceTolerance)
            {
                continue;
            }
            if (!results.Contains(col))
            {
                results.Add(col);
            }
        }
    }

    private void RegisterDropThroughIgnore(Collider2D col)
    {
        if (col == null) return;

        for (int i = 0; i < activeDropIgnoredPlatforms.Count; i++)
        {
            if (activeDropIgnoredPlatforms[i].collider == col)
            {
                IgnoredDropPlatform updated = activeDropIgnoredPlatforms[i];
                updated.startTime = Time.time;
                activeDropIgnoredPlatforms[i] = updated;
                return;
            }
        }

        if (playerBoxCollider != null)
        {
            Physics2D.IgnoreCollision(col, playerBoxCollider, true);
        }
        if (playerCapsuleCollider != null)
        {
            Physics2D.IgnoreCollision(col, playerCapsuleCollider, true);
        }
        if (groundCheck != null)
        {
            groundCheck.AddDropThroughIgnoredCollider(col);
        }

        activeDropIgnoredPlatforms.Add(new IgnoredDropPlatform
        {
            collider = col,
            startTime = Time.time
        });
    }

    private void UpdateDropThroughIgnoredPlatforms()
    {
        if (activeDropIgnoredPlatforms.Count == 0) return;

        bool hasPlayerBounds = TryGetPlayerCombinedBounds(out Bounds playerCombinedBounds);

        for (int i = activeDropIgnoredPlatforms.Count - 1; i >= 0; i--)
        {
            IgnoredDropPlatform entry = activeDropIgnoredPlatforms[i];
            Collider2D col = entry.collider;
            if (col == null)
            {
                if (groundCheck != null)
                {
                    groundCheck.RemoveDropThroughIgnoredCollider(col);
                }
                activeDropIgnoredPlatforms.RemoveAt(i);
                continue;
            }

            float elapsed = Time.time - entry.startTime;
            if (elapsed < dropMinIgnoreTime)
            {
                continue;
            }

            bool intersects = hasPlayerBounds && col.bounds.Intersects(playerCombinedBounds);
            if (!intersects || elapsed >= dropMaxIgnoreTime)
            {
                if (playerBoxCollider != null)
                {
                    Physics2D.IgnoreCollision(col, playerBoxCollider, false);
                }
                if (playerCapsuleCollider != null)
                {
                    Physics2D.IgnoreCollision(col, playerCapsuleCollider, false);
                }
                if (groundCheck != null)
                {
                    groundCheck.RemoveDropThroughIgnoredCollider(col);
                }
                activeDropIgnoredPlatforms.RemoveAt(i);
            }
        }
    }

    private void RestoreAllDropThroughIgnoredPlatforms()
    {
        for (int i = activeDropIgnoredPlatforms.Count - 1; i >= 0; i--)
        {
            Collider2D col = activeDropIgnoredPlatforms[i].collider;
            if (col != null)
            {
                if (playerBoxCollider != null)
                {
                    Physics2D.IgnoreCollision(col, playerBoxCollider, false);
                }
                if (playerCapsuleCollider != null)
                {
                    Physics2D.IgnoreCollision(col, playerCapsuleCollider, false);
                }
            }
        }

        activeDropIgnoredPlatforms.Clear();
        if (groundCheck != null)
        {
            groundCheck.ClearDropThroughIgnoredColliders();
        }
    }

    private bool TryGetPlayerCombinedBounds(out Bounds combinedBounds)
    {
        if (playerBoxCollider != null && playerCapsuleCollider != null)
        {
            combinedBounds = playerBoxCollider.bounds;
            combinedBounds.Encapsulate(playerCapsuleCollider.bounds);
            return true;
        }
        if (playerBoxCollider != null)
        {
            combinedBounds = playerBoxCollider.bounds;
            return true;
        }
        if (playerCapsuleCollider != null)
        {
            combinedBounds = playerCapsuleCollider.bounds;
            return true;
        }

        combinedBounds = default;
        return false;
    }

    private void SyncSitdownState()
    {
        if (animator == null || groundCheck == null) return;
        if (!InputManager.HasInstance || InputManager.Instance == null) return;

        bool downPressed = InputManager.Instance.downPressed;
        bool wantsSit = downPressed
            && inputmove == 0f
            && !inputattack
            && !damaged
            && !dead
            && !dashing
            && !isAiming
            && !isBowDelay
            && !castFinished
            && !animator.GetBool("cast");

        if (groundCheck.grounded)
        {
            if (wantsSit)
            {
                animator.SetBool("sitdown", true);
            }
            else if (!downPressed)
            {
                animator.SetBool("sitdown", false);
            }
        }
        else
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            bool inSitdownState = stateInfo.IsName("sitDown");
            if (!inSitdownState && !animator.IsInTransition(0))
            {
                animator.SetBool("sitdown", false);
            }
            else if (!downPressed && !inSitdownState)
            {
                animator.SetBool("sitdown", false);
            }
        }
    }
    private void GroundFixCheck()
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName("run") || stateInfo.IsName("dash") || stateInfo.IsName("knockback") || !groundFix)
        {
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        else
        {
            body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        }
    }
}
