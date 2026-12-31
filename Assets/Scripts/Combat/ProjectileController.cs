using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

public class ProjectileController : PoolAble
{
    [HideInInspector] public int power;           // 발사체 공격력. 발사한 개체의 atk를 따른다
    [SerializeField] public float damageMultiplier = 1f; // 발사체 공격력 배율
    [Header("Properties")]
    public bool magic = false; // 마법데미지로 방어력을 무시한다.
    public bool breakable = false; // 플레이어의 공격으로 파괴할 수 있다.
    public bool rotate;        // 발사체가 중력의 영향을 받아서 곡사가 되는 경우 체크
    public bool penetrate;      // 발사체가 관통 속성이면 체크 (hit시 파괴되지 않으며, 라이프 타임이 끝나야 사라짐)
    public bool breakWall = false;      // 파괴 가능한 벽을 파괴한다.
    public string cleanUpFxName;  // 오브젝트가 사라질때 (또는 hit 시키고 사라질때도) 표시할 FX. 비워두면 표시하지 않음
    [Header("Homing")]
    public bool homing;         // 유도탄
    public bool straight;      // 발사체가 X축으로 직진하는 경우 체크
    public float homingRotate;   // 유도 각도
    public float homingStartTime; // 발사 후 유도를 시작할 시간
    public float homingEndTime;  // 유도 종료 시간 (유도 시작 후 경과 시간)
    [Header("Spine")]
    public bool spine;         // 가시는 생성 시 바로 코루틴 작동
    public float durationUp;
    public float durationDown;
    public float stayTime;
    public float spineSize;

    [Header("Spine Bomb")]
    public bool spineBomb; // 줄기가 솟은 뒤 폭발 발사체를 생성하고 사라진다.
    public string spineExplosionProjectile = "spine_explosion";
    public bool useChainProjectileForSpineBomb = true; // true면 chainProjectile을 우선 사용한다.
    public Vector2 spineExplosionOffset;

    [Header("Boomerang")]
    public bool boomerang;         // 부메랑
    public float initialSpeed = 10f;
    public float decelerationDuration = 0.8f;
    public float returnSpeed = 6f;
    public float returnDelay = 0.2f;
    public float rotationSpeed = 360f; // 초당 회전 각도 (양수면 시계방향)
    public float returnThreshold = 0.3f; // 원래 위치에 가까워졌을 때 회수
    private bool returning = false;
    private Vector2 origin;

    [Header("AddForce")]
    public bool addForce;
    public float addForcePowerX;
    public float addForcePowerY;
    [Header("Acceleration (Optional)")]
    public bool accelActive = false; // 내부 사용: 가속 활성화 여부
    public float accel = 0f;          // 가속도 (m/s^2 느낌). +면 빨라짐, 0이면 비활성
    public float maxAccelSpeed = 0f;  // 최댓속도 캡. 0(이하)면 무제한
    [Header("AddChain")]
    public string chainProjectile;

    [Header("Common Properties")]
    private Rigidbody2D rigidBody;
    public float lifeTime;   // 발사체가 자동적으로 파괴될때까지의 시간
    public bool fromPlayer;     // 유저가 발사하는 경우에는 체크
    public bool onHitCleanUp; // 발사체가 대상에게 Hit 시 발사체를 지울것인지 체크. true면 바로 사라지고, false면 lifetime까지 남는다

    [Header("Trap Projectile")]
    public bool isTrapProjectile = false; // 함정용 발사체 여부
    public float trapDamageRatio = 0.1f; // MHP 비율 데미지

    [Header("Area Damage")]
    public bool areaDamage = false; // 일정 시간 남아있는 피해영역이면 체크
    public float areaDamageInterval = 0.5f; // 같은 대상에게 반복 피해를 주는 간격
    public bool areaDamageOnEnter = true; // 처음 닿는 순간에도 피해를 줄지 여부

    private float timer;
    private float speed;
    private float count = 0f;
    private Transform target;
    private TrailRenderer trailRenderer;
    private float shootDir; // 발사 방향. 발사할 객체로부터 넘어온다
    [HideInInspector] public Vector2 moveDir = new Vector2(0f, 0f); // 발사체의 이동 방향값 (주로 x축만 사용)
    private float homingElapsedTime; // 유도 시작 후 경과 시간
    private bool init;
    private Quaternion initRotation;
    private Vector3 initLocalScale = Vector3.one;
    private float initDamageMultiplier = 1f;
    private bool defaultsCaptured;
    private BoxCollider2D cachedBoxCollider;
    private Vector2 initBoxColliderSize;
    private Vector2 initBoxColliderOffset;
    private CircleCollider2D cachedCircleCollider;
    private float initCircleColliderRadius;
    private Vector2 initCircleColliderOffset;
    private CapsuleCollider2D cachedCapsuleCollider;
    private Vector2 initCapsuleColliderSize;
    private Vector2 initCapsuleColliderOffset;
    private Coroutine spineRoutine;
    private readonly Dictionary<StatsManager, float> areaDamageTimers = new();
    private readonly BibleProjectileRuntimeState bibleRuntimeState = new BibleProjectileRuntimeState();

    public BibleProjectileRuntimeState BibleState => bibleRuntimeState;
    private NCVfxProjectile bibleVfxView;

    private const float OrbGrowthSeconds = 0.5f;
    private const float OrbScalePerStage = 0.25f;
    private const float OrbPowerPerStage = 0.25f;
    private int orbStageCap;
    private float orbInterval;
    private Vector3 orbBaseScale;

    // Keep player shields independent of the projectile-vs-projectile layer matrix.
    private static readonly List<ProjectileController> activeShields = new List<ProjectileController>(4);
    private Collider2D shieldCollider;
    private List<Collider2D> shieldContacts;
    private bool blocking;
    internal OrbitProjectile OrbitOwner { get; set; }

    public BibleSource bibleSource;
    public BibleAttack bibleAttack;
    internal bool FromTrap, SeesGrace;
    [System.NonSerialized] internal NCZombieShot NCZLease;
    internal bool IsBlast;
    private Vector2 lastCenter;
    private SanctuaryZone pendingTouch;
    internal void TouchZone(SanctuaryZone zone)
    {
        if (!init || !zone || Attack!=BibleAttack.Shot || Origin!=BibleSource.Enemy) return;
        // Give a body collider earlier on this same segment its normal OnTriggerEnter callback.
        if ((ShotCenter-lastCenter).sqrMagnitude > 1e-8f) pendingTouch = zone;
        else CheckSanctuary(null,true);
    }
    private bool ResolveZoneTouch()
    {
        bool touching = pendingTouch && pendingTouch == SanctuaryZone.Active;
        pendingTouch = null;
        return CheckSanctuary(null,touching);
    }
    private void LateUpdate()
    {
        if (pendingTouch && Time.deltaTime > 0) ResolveZoneTouch();
    }
    private Collider2D projectileBody;
    private BibleAttack inferred;
    private bool classified;
    private bool trapPrefab;
    private Vector2 ShotCenter => projectileBody && projectileBody.enabled ?
        (Vector2)projectileBody.bounds.center : (Vector2)transform.position;
    private BibleSource Origin => FromTrap || isTrapProjectile || trapPrefab ? BibleSource.Trap :
        fromPlayer || BibleState.IsConfigured ? BibleSource.Ally :
        bibleSource == BibleSource.Auto ? BibleSource.Enemy : bibleSource;
    private BibleAttack Attack => bibleAttack != BibleAttack.Auto ? bibleAttack :
        inferred == BibleAttack.Laser ? inferred : IsBlast || areaDamage || spine || spineBomb ? BibleAttack.Area : inferred;

    private void Classify()
    {
        classified = true;
        projectileBody = GetComponent<Collider2D>();
        if (!projectileBody) projectileBody = GetComponentInChildren<Collider2D>();
        string key = name.Replace("(Clone)", "").Replace("Projectile_", "").ToLowerInvariant();
        trapPrefab = key.EndsWith("_trap");
        if (key.Contains("beam") || key.EndsWith("ray")) inferred = BibleAttack.Laser;
        else if (key.Contains("explosion") || key.Contains("pillar") || key.Contains("thunder") ||
            key.StartsWith("spine") || key.StartsWith("selfbomb") || key.StartsWith("firebreath") ||
            key == "earthquake" || key == "powerbomb" || key == "angel_barrier" || key == "barrier")
            inferred = BibleAttack.Area;
        else
        {
            inferred = BibleAttack.Shot;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!fromPlayer && !areaDamage && !trapPrefab && bibleAttack == BibleAttack.Auto &&
                !KnownShots.Contains(key)) Debug.LogWarning("[Bible4] Check projectile classification: " + name,this);
#endif
        }
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static readonly HashSet<string> KnownShots = new HashSet<string>(
        ("acid angel_homing angel_straight arrow arrow_elfarcher arrow_enoch blackfeather bloodmagic bomb "+
        "boomerang bounce bullet_blue bullet_green bullet_red bullet_yellow dagger dagger_enoch fireball firebomb "+
        "javelin lb_firebomb megido saber_firewave saber_firewave_small saber_firebomb whitefeather zombie_bomb").Split(' '));
#endif

    internal bool CheckSanctuary(Collider2D victim, bool touching = false)
    {
        var zone = SanctuaryZone.Active;
        if (!zone || !init || !isActiveAndEnabled || Origin != BibleSource.Enemy || Attack != BibleAttack.Shot) return false;
        var ext = projectileBody ? projectileBody.bounds.extents : Vector3.zero;
        if (!zone.Intercept(lastCenter,ShotCenter,Mathf.Min(ext.x,ext.y),victim,touching)) return false;
        CleanUp();
        return true;
    }

    private void Awake()
    {
        Classify();
        if(TryGetComponent(out Rigidbody2D _rigidBody))
        {
            rigidBody = _rigidBody;
        }
        if (TryGetComponent(out TrailRenderer _trailRenderer))
        {
            trailRenderer = _trailRenderer;
        }
        CaptureInitialDefaults();
    }

    public void CaptureInitialDefaults(bool force = false)
    {
        if (defaultsCaptured && !force)
        {
            CaptureMissingColliders();
            return;
        }

        defaultsCaptured = true;
        initRotation = transform.localRotation;
        initLocalScale = transform.localScale;
        initDamageMultiplier = damageMultiplier;

        cachedBoxCollider = null;
        cachedCircleCollider = null;
        cachedCapsuleCollider = null;
        CaptureMissingColliders();
    }

    private void CaptureMissingColliders()
    {
        if (cachedBoxCollider == null && TryGetComponent(out BoxCollider2D box))
        {
            cachedBoxCollider = box;
            initBoxColliderSize = box.size;
            initBoxColliderOffset = box.offset;
        }

        if (cachedCircleCollider == null && TryGetComponent(out CircleCollider2D circle))
        {
            cachedCircleCollider = circle;
            initCircleColliderRadius = circle.radius;
            initCircleColliderOffset = circle.offset;
        }

        if (cachedCapsuleCollider == null && TryGetComponent(out CapsuleCollider2D capsule))
        {
            cachedCapsuleCollider = capsule;
            initCapsuleColliderSize = capsule.size;
            initCapsuleColliderOffset = capsule.offset;
        }
    }

    public void ConfigureBibleCast(BibleCastContext context, int basePower)
    {
        CaptureInitialDefaults();
        // RangeAttack calls ShootProjectile before its configuration callback.
        float facing = shootDir;
        ResetBibleRuntimeState();
        count = 0f;
        bibleRuntimeState.CopyFrom(context, basePower);
        if (context != null)
        {
            if (context.MagicType == EMagicType.holyray &&
                context.TryGetValue(BibleAbilityEffectKey.RayWidthScale, out float width))
            {
                // Vertical ray: scale art and hitbox together, exactly once.
                transform.localScale = Vector3.Scale(initLocalScale, new Vector3(width, 1f, 1f));
            }
            else if (context.MagicType == EMagicType.megido)
            {
                shootDir = facing;
                orbBaseScale = initLocalScale;
                if (facing != 0f) orbBaseScale.x = Mathf.Abs(orbBaseScale.x) * Mathf.Sign(facing);
                transform.localScale = orbBaseScale;
                if (lifeTime > 0f && context.TryGetValue(BibleAbilityEffectKey.OrbStageCap, out float cap))
                {
                    orbStageCap = Mathf.Clamp(Mathf.RoundToInt(cap), 2, 3);
                    orbInterval = Mathf.Min(OrbGrowthSeconds, lifeTime / 3f);
                }
            }
            else if (context.MagicType == EMagicType.barrier &&
                     context.HasEffect(BibleAbilityEffectKey.OrbitBlock))
            {
                if (!shieldCollider) shieldCollider = GetComponentInChildren<Collider2D>(true);
                if (shieldContacts == null) shieldContacts = new List<Collider2D>(8);
                blocking = true;
                activeShields.Add(this);
            }
        }
        bibleVfxView = NCVfxProjectile.Bind(this, context);
        if (gameObject.activeSelf)
        {
            init = true;
        }
    }

    private void UpdateOrbGrowth(float age)
    {
        if (orbStageCap < 2) return;
        int stage = age >= 2f * orbInterval && orbStageCap >= 3 ? 3 :
                    age >= orbInterval ? 2 : 1;
        int steps = stage - 1;
        if (steps <= bibleRuntimeState.ActionCounter) return;
        bibleRuntimeState.ActionCounter = steps;
        bibleRuntimeState.PowerScale = 1f + steps * OrbPowerPerStage;
        float scale = 1f + steps * OrbScalePerStage;
        transform.localScale = Vector3.Scale(orbBaseScale, new Vector3(scale, scale, 1f));
        damageMultiplier = initDamageMultiplier * bibleRuntimeState.PowerScale;
    }

    private bool IsEnemyShot => init && isActiveAndEnabled && !fromPlayer &&
        !bibleRuntimeState.IsConfigured && !isTrapProjectile && !areaDamage && !spine && !spineBomb;

    private bool TryBlockShot(ProjectileController shot)
    {
        if (!blocking || !init || !isActiveAndEnabled || !shot || !shot.IsEnemyShot) return false;
        // Commit consumption before either pool callback. No hit damage or chain projectile.
        blocking = false;
        activeShields.Remove(this);
        if (bibleVfxView) bibleVfxView.ShieldFlash(true);
        shot.CleanUp();
        CleanUp();
        return true;
    }

    private void CheckShieldContacts()
    {
        if (!shieldCollider || !shieldCollider.enabled || !shieldCollider.gameObject.activeInHierarchy) return;
        int hits = shieldCollider.Overlap(new ContactFilter2D { useTriggers = true }, shieldContacts);
        for (int i = 0; i < hits; i++)
        {
            Collider2D other = shieldContacts[i];
            if (other && TryBlockShot(other.GetComponentInParent<ProjectileController>())) break;
        }
        shieldContacts.Clear();
    }

    private bool BlockBeforeBodyHit()
    {
        // The body trigger can arrive first when both contacts occur in one physics step.
        if (activeShields.Count == 0 || !IsEnemyShot) return false;
        Collider2D shotCollider = GetComponentInChildren<Collider2D>();
        if (!shotCollider || !shotCollider.enabled) return false;
        for (int i = activeShields.Count - 1; i >= 0; i--)
        {
            ProjectileController shield = activeShields[i];
            if (!shield || !shield.shieldCollider || !shield.shieldCollider.enabled || !shield.shieldCollider.gameObject.activeInHierarchy) continue;
            ColliderDistance2D d = shield.shieldCollider.Distance(shotCollider);
            if (d.isValid && d.distance <= 0f && shield.TryBlockShot(this)) return true;
        }
        return false;
    }

    public void ResetBibleRuntimeState()
    {
        if (bibleVfxView) bibleVfxView.StopVisual();
        bibleVfxView = null;
        CaptureInitialDefaults();

        OrbitOwner = null;
        orbStageCap = 0;
        orbInterval = 0f;
        if (blocking)
        {
            blocking = false;
            activeShields.Remove(this);
        }
        shieldContacts?.Clear();
        damageMultiplier = initDamageMultiplier;
        transform.localScale = initLocalScale;

        if (cachedBoxCollider != null)
        {
            cachedBoxCollider.size = initBoxColliderSize;
            cachedBoxCollider.offset = initBoxColliderOffset;
        }

        if (cachedCircleCollider != null)
        {
            cachedCircleCollider.radius = initCircleColliderRadius;
            cachedCircleCollider.offset = initCircleColliderOffset;
        }

        if (cachedCapsuleCollider != null)
        {
            cachedCapsuleCollider.size = initCapsuleColliderSize;
            cachedCapsuleCollider.offset = initCapsuleColliderOffset;
        }

        target = null;
        moveDir = Vector2.zero;
        shootDir = 0f;
        bibleRuntimeState.Reset();
    }

    private void OnEnable()
    {
        if (!classified) Classify();
        lastCenter = ShotCenter;
        CaptureInitialDefaults();
        init = true;
        areaDamageTimers.Clear();

        if (spineBomb)
        {
            spineRoutine = StartCoroutine(SpineBombRoutine());
        }
        else if (spine)
        {
            SpineProjectile();
        }
    }

    private void OnDisable()
    {
        IsBlast = FromTrap = SeesGrace = false;
        pendingTouch = null;
        init = false;
        ResetBibleRuntimeState();
    }

    private void FixedUpdate()
    {
        if (BibleState.IsConfigured && BibleState.MagicType == EMagicType.spirit) return;
        if (ResolveZoneTouch()) return;
        lastCenter = ShotCenter;
        if (homing && !SeesGrace && Origin == BibleSource.Enemy && BibleRuntime.Hidden(target))
        {
            if (rigidBody && homingElapsedTime > 0 && moveDir.sqrMagnitude > 0)
                rigidBody.linearVelocity = moveDir.normalized * speed * shootDir;
            homing = false;
            target = null;
            accelActive = false;
        }
        if (init)
        {
            count += Time.fixedDeltaTime;
            if (count > lifeTime && !(spineBomb && lifeTime <= 0f))
            {
                if (!spineBomb && !areaDamage && !string.IsNullOrEmpty(chainProjectile))
                {
                    // Suppress only the stock visual burst for a timed-out Bible shield.
                    bool customExpiry = bibleVfxView && chainProjectile == "Fx_Explosion" &&
                        BibleState.MagicId == 28 && bibleVfxView.ShieldFlash(false);
                    if (!customExpiry) ChainProjectile();
                }
                CleanUp();
                return;
            }

            if (orbStageCap > 1) UpdateOrbGrowth(count);
            if (blocking)
            {
                CheckShieldContacts();
                if (!init) return;
            }

            // (A) 직선 비행 가속 처리: homing/boomerang/returning 아닐 때만
            if (accelActive && !homing && !boomerang && !returning)
            {
                Vector2 v = rigidBody.linearVelocity;
                float s = v.magnitude;
                if (s > 0.0001f)
                {
                    // 속도 = 속도 + a * dt (최솟값 0 보장)
                    s = Mathf.Max(0f, s + accel * Time.fixedDeltaTime);
                    if (maxAccelSpeed > 0f) s = Mathf.Min(s, maxAccelSpeed);
                    rigidBody.linearVelocity = v.normalized * s;
                }
            }
            if (enabled && rotate)
            {
                RotateProjectile();
            }
            if (enabled && homing)
            {
                if (timer <= 0f)
                {
                    homingElapsedTime += Time.fixedDeltaTime;

                    // homingEndTime 체크
                    if (homingElapsedTime >= homingEndTime)
                    {
                        // 유도 종료 → 현재 각도로 직선 이동 시작
                        homing = false;
                        float moveDirAngle = transform.rotation.eulerAngles.z * Mathf.Deg2Rad;
                        Vector2 straightDirection = new Vector2(Mathf.Cos(moveDirAngle), Mathf.Sin(moveDirAngle));
                        rigidBody.linearVelocity = straightDirection * speed * shootDir;
                        // ※ 유도 종료 후엔 위 (A) 로직에 의해 가속이 다시 적용됨 (accelActive=true 인 경우)
                    }
                    else
                    {
                        HomingToTarget();
                    }
                }
                else
                {
                    timer -= Time.fixedDeltaTime;
                }
            }
            if (returning)
            {
                Vector2 toOrigin = (origin - rigidBody.position);
                float distance = toOrigin.magnitude;

                if (distance < returnThreshold)
                {
                    CleanUp();
                    return;
                }

                rigidBody.linearVelocity = toOrigin.normalized * returnSpeed;
            }
            if (boomerang)
            {
                Debug.DrawLine(rigidBody.position, origin, Color.green, 0.1f);
                // 회전 적용 (시계 방향으로 회전)
                transform.Rotate(0f, 0f, -rotationSpeed * Time.fixedDeltaTime);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (init && SanctuaryZone.Active && (ShouldHitTarget(collision) || collision.CompareTag("Ground")) &&
            CheckSanctuary(collision)) return;
        if (!init || !isActiveAndEnabled) return;
        if (blocking && TryBlockShot(collision.GetComponentInParent<ProjectileController>())) return;
        if (collision.CompareTag("Ground"))
        {
            HandleGroundHit(collision);
            return;
        }

        if (!ShouldHitTarget(collision))
        {
            return;
        }

        if (!fromPlayer && BlockBeforeBodyHit()) return;
        if (areaDamage && !areaDamageOnEnter)
        {
            RegisterAreaDamageCooldown(collision);
            return;
        }

        ProjectileHit(collision);
        RegisterAreaDamageCooldown(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!areaDamage || !init)
        {
            return;
        }

        if (!ShouldHitTarget(collision))
        {
            return;
        }

        if (!collision.TryGetComponent(out StatsManager statsManager))
        {
            return;
        }

        float interval = Mathf.Max(0.02f, areaDamageInterval);

        if (!areaDamageTimers.TryGetValue(statsManager, out float nextDamageTime))
        {
            if (!areaDamageOnEnter)
            {
                areaDamageTimers[statsManager] = Time.time + interval;
                return;
            }

            nextDamageTime = 0f;
        }

        if (Time.time < nextDamageTime)
        {
            return;
        }

        ProjectileHit(collision);
        areaDamageTimers[statsManager] = Time.time + interval;
    }

    private bool ShouldHitTarget(Collider2D collision)
    {
        if (collision.CompareTag("PlayerBody") || collision.CompareTag("Npc"))
        {
            return !fromPlayer;
        }

        if (collision.CompareTag("Enemy"))
        {
            return fromPlayer;
        }

        return false;
    }

    private void RegisterAreaDamageCooldown(Collider2D collision)
    {
        if (!areaDamage)
        {
            return;
        }

        if (collision.TryGetComponent(out StatsManager statsManager))
        {
            areaDamageTimers[statsManager] = Time.time + Mathf.Max(0.02f, areaDamageInterval);
        }
    }

    private void HandleGroundHit(Collider2D collision)
    {
        if (breakWall && DataBase.Instance.activateBreakWall)
        {
            collision.gameObject.TryGetComponent(out BreakableWall breakableWall);
            if (breakableWall != null)
            {
                breakableWall.DestroyWall(true);
            }
        }

        if (penetrate)
        {
            return;
        }

        if (!string.IsNullOrEmpty(chainProjectile))
        {
            ChainProjectile();
        }

        if (init)
        {
            CleanUp();
        }
    }

    public void ShootProjectile(int _damage, float _dir, float _x, float _y)
    {
        power = _damage;
        shootDir = _dir;
        transform.localScale = new Vector3(shootDir, 1f, 1f);

        if (_x == 0f && _y == 0f)
        {
            return;
        }
        else
        {
            rigidBody.linearVelocity = new Vector2(shootDir * _x, _y);
        }
    }

    public void ShootProjectileToTarget(int _damage, Vector2 _dir, float _speed)
    {
        power = _damage;
        rigidBody.linearVelocity = _dir * _speed;
    }

    public void RotateProjectile()
    {
        Vector2 v = rigidBody.linearVelocity;
        if (v.sqrMagnitude < 0.000001f) return; // 정지 시 회전 생략(원하면 제거)

        float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

        // 좌우 반전(localScale.x < 0) 상태라면 180도 보정
        if (transform.localScale.x < 0f)
            ang += 180f;

        transform.rotation = Quaternion.Euler(0f, 0f, ang);
    }
    public void HomingProjectile(int _damage, Transform _pos, float _dir, float _x, float _y, float _speed)
    {
        power = _damage;
        target = _pos;
        speed = _speed;
        shootDir = _dir;
        timer = homingStartTime;
        homingElapsedTime = 0f; // 유도 경과 시간 초기화
        if (straight)
        {
            transform.localScale = new Vector3(shootDir, 1f, 1f);
            rigidBody.linearVelocity = new Vector2(shootDir * _x, 0f);
        }
        else
        {
            rigidBody.linearVelocity = new Vector2(_x, _y);
        }
        homing = true;
    }
    public void HomingToTarget()
    {
        Vector2 dir = transform.right;
        Vector2 targetDir = target.position - transform.position;
        // 바라보는 방향과 타겟 방향 외적
        Vector3 crossVec = Vector3.Cross(dir, targetDir);
        // 상향 벡터와 외적으로 생성한 벡터 내적
        float inner = Vector3.Dot(Vector3.forward, crossVec);
        // 내적이 0보다 크면 오른쪽 0보다 작으면 왼쪽으로 회전
        float addAngle = inner * shootDir > 0 ? homingRotate * Time.fixedDeltaTime : -homingRotate * Time.fixedDeltaTime;
        float saveAngle = addAngle + transform.rotation.eulerAngles.z;
        transform.rotation = Quaternion.Euler(0, 0, saveAngle);
        float moveDirAngle = transform.rotation.eulerAngles.z * Mathf.Deg2Rad;
        moveDir = new Vector2(Mathf.Cos(moveDirAngle), Mathf.Sin(moveDirAngle));
        Vector2 movePosition = rigidBody.position + (moveDir * speed * shootDir) * Time.fixedDeltaTime;
        rigidBody.rotation = shootDir * moveDirAngle;
        rigidBody.MovePosition(movePosition);
    }

    private void ChainProjectile()
    {
        var projectile = ObjectPoolManager.instance.GetGo(chainProjectile, transform.position);
        if (projectile != null && projectile.TryGetComponent<ProjectileController>(out var controller))
        {
            controller.power = power;
            controller.damageMultiplier = damageMultiplier;
            controller.fromPlayer = fromPlayer;
            controller.FromTrap = Origin == BibleSource.Trap;
            controller.SeesGrace = SeesGrace;
            controller.magic = magic;
            controller.moveDir = moveDir;
            controller.addForcePowerX = addForcePowerX;
            controller.addForcePowerY = addForcePowerY;
        }
    }
    private void CleanUpFX()
    {
        if (!string.IsNullOrEmpty(cleanUpFxName))
        {
            ObjectPoolManager.instance.GetGo(cleanUpFxName, transform.position);
        }
    }

    public void SpineProjectile()
    {
        spineRoutine = StartCoroutine(SpineRoutine());
    }

    private IEnumerator SpineRoutine()
    {

        Vector3 start = transform.position;
        Vector3 peak = start + Vector3.up * spineSize;

        float timer = 0f;
        while (timer < durationUp)
        {
            timer += Time.deltaTime;
            float t = timer / durationUp;
            transform.position = Vector3.Lerp(start, peak, t);
            yield return null;
        }

        yield return new WaitForSeconds(stayTime);

        timer = 0f;
        while (timer < durationDown)
        {
            timer += Time.deltaTime;
            float t = timer / durationDown;
            transform.position = Vector3.Lerp(peak, start, t);
            yield return null;
        }

        spineRoutine = null;
    }

    private IEnumerator SpineBombRoutine()
    {
        Vector3 start = transform.position;
        Vector3 peak = start + Vector3.up * spineSize;

        float upDuration = Mathf.Max(0.0001f, durationUp);
        float timer = 0f;

        while (timer < upDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / upDuration);
            transform.position = Vector3.Lerp(start, peak, t);
            yield return null;
        }

        transform.position = peak;

        if (stayTime > 0f)
        {
            yield return new WaitForSeconds(stayTime);
        }

        SpawnSpineExplosion();
        CleanUpFX();
        spineRoutine = null;
        CleanUp();
    }

    private void SpawnSpineExplosion()
    {
        string projectileName = useChainProjectileForSpineBomb && !string.IsNullOrEmpty(chainProjectile)
            ? chainProjectile
            : spineExplosionProjectile;

        if (string.IsNullOrEmpty(projectileName))
        {
            return;
        }

        Vector2 spawnPos = (Vector2)transform.position + spineExplosionOffset;
        var projectile = ObjectPoolManager.instance.GetGo(projectileName, spawnPos);

        if (projectile != null && projectile.TryGetComponent<ProjectileController>(out var controller))
        {
            controller.power = power;
            controller.fromPlayer = fromPlayer;
            controller.FromTrap = Origin == BibleSource.Trap;
            controller.SeesGrace = SeesGrace;
            controller.magic = magic;
            controller.moveDir = moveDir;
        }
    }

    public void BoomerangProjectile(int _damage, float _dir)
    {
        power = _damage;
        moveDir = new Vector2(_dir, 0f);
        origin = rigidBody.position;
        rigidBody.linearVelocity = moveDir * initialSpeed;
        returning = false;
        StartCoroutine(BoomerangRoutine());
    }

    IEnumerator BoomerangRoutine()
    {
        float timer = 0f;

        // 1. 감속 구간
        while (timer < decelerationDuration)
        {
            timer += Time.fixedDeltaTime;
            float t = timer / decelerationDuration;
            rigidBody.linearVelocity = Vector2.Lerp(moveDir * initialSpeed, Vector2.zero, t);
            yield return new WaitForFixedUpdate();
        }

        // 2. 잠시 대기 후 회귀 시작
        yield return new WaitForSeconds(returnDelay);
        returning = true;
    }

    // IgnoreHit라면 전체 코드 스킵, IgnoreDamage라면 피해입힌 다음에 대상이 공중에 있는지 체크.

    private void ProjectileHit(Collider2D collision)
    {
        if (SanctuaryZone.Active && Origin == BibleSource.Enemy &&
            (Attack == BibleAttack.Area || Attack == BibleAttack.Laser) && SanctuaryZone.Guard(collision)) return;
        if (collision.TryGetComponent(out StatsManager _statsManager))
        {
            var lease = NCZLease;
            if (lease && lease.HasHit(_statsManager)) return;
            int leaseTicket = lease ? lease.Ticket : 0;
            int damage;
            if (_statsManager.IgnoreHit)
            {
                return;
            }
            // 함정용 발사체는 MHP 비율로 데미지 계산 (방어력 무시)
            if (isTrapProjectile)
            {
                damage = Mathf.RoundToInt(_statsManager.stats.maxHp * trapDamageRatio);
            }
            else
            {
                int scaledPower = Mathf.RoundToInt(power * Mathf.Max(0f, damageMultiplier));

                if (!magic)
                {
                    damage = _statsManager.DamageCaculator(scaledPower, _statsManager.stats.def, false, false);
                }
                else
                {
                    damage = _statsManager.DamageCaculator(scaledPower, _statsManager.stats.def, true, false);
                }
            }

            if (_statsManager.TryEnterDamageGate(damage, moveDir, addForcePowerX, addForcePowerY, magic, 0))
            {
                if (lease) lease.Record(_statsManager, leaseTicket);
                // 실제로 1회 통과한 경우만 후속 처리
                if (!areaDamage && !string.IsNullOrEmpty(chainProjectile)) ChainProjectile();
                if (onHitCleanUp)
                {
                    CleanUpFX();
                    CleanUp();
                }
            }
        }
    }

    public void ProjectileBreak()
    {
        ObjectPoolManager.instance.GetGo("Fx_Hit", transform.position);
    }

    // CleanUp 메서드에 함정용 변수 초기화 추가 (기존 CleanUp 메서드 끝에 추가)
    public void CleanUp()
    {
        if (spineRoutine != null)
        {
            StopCoroutine(spineRoutine);
            spineRoutine = null;
        }

        areaDamageTimers.Clear();
        count = 0f;
        homingElapsedTime = 0f;
        power = 0;
        if (rigidBody != null)
        {
            rigidBody.linearVelocity = new Vector2(0f, 0f);
        }
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            float oldTime = trailRenderer.time;
            trailRenderer.time = 0f;
            trailRenderer.Clear();
            trailRenderer.time = oldTime;
            trailRenderer.emitting = true;
        }
        transform.rotation = initRotation;
        homing = false;
        // 함정용 변수 초기화
        isTrapProjectile = false;
        trapDamageRatio = 0.1f;
        ResetBibleRuntimeState();
        if (init)
        {
            init = false;
            if (Pool != null)
            {
                ReleaseObject();
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
