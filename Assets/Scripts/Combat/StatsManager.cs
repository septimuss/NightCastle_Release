using Asset.Scripts.Manager;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatsManager : MonoBehaviour
{
    [SerializeField] public bool isPlayer;
    [SerializeField] private bool ignoreMeleeDamage;
    [SerializeField] private bool blockDisplay;
    [SerializeField] private bool ignoreHit;
    [SerializeField] private Transform damageNumPos;


    [HideInInspector] public bool damaged;
    private bool knockback;
    public float interval;

    [Header("넉백 데이터")]
    public Vector2 knockbackDirection;
    public float knockbackPowerX;
    public float knockbackPowerY;

    [Header("Damage Gate")]
    [SerializeField] private bool useDamageGate = false;   // 플레이어만 true
    [SerializeField] private float iFrameSeconds = 0.55f; // 무적 시간
    [SerializeField] private bool gateSameFrame = true;   // 같은 프레임 중복 차단
    [SerializeField] private bool gateBySourceToken = false; // 같은 소스(발사체 등) 토큰 차단
    [SerializeField] private bool manageIFramesInternally = true; // 추가: 적은 true(코드에서 자동 해제), 플레이어는 false(애니메이터에서 해제)

    // 풀 재사용/재활성 시 초기화 옵션 (적 프리팹은 true 권장, 플레이어는 false)
    [Header("Pooling/Reuse Reset")]
    [SerializeField] private bool resetGateOnEnable = true;       // 재활성화 때 게이트 상태 리셋
    [SerializeField] private bool clearIgnoreHitOnEnable = true;  // 재활성화 때 무적 강제 해제(적만 true)

    private int _lastDamageFrame = -999999;
    private float _invincibleUntil = -1f;
    private int _lastSourceToken = 0; // 발사체/공격이 전달해주는 선택 토큰(없으면 0)

    [Header("Stats")]
    public Stats stats = new Stats();

    public int charaterId;
    public int currentLevel = 1;

    private Coroutine coroutine;


    /// <summary>
    /// 외부(Projectile/AttackCollider)에서 "플레이어에게 피해 요청" 시, 반드시 이 API를 먼저 호출.
    /// 승인(true)일 때만 실제 데미지 적용 로직(TakeDamage 등)을 실행하세요.
    /// </summary>
    public bool TryEnterDamageGate(int damage, Vector2 knockDir, float forceX, float forceY, bool magic, int sourceToken = 0)
    {
        if (isPlayer && LoadingSceneController.ProtectArrival) return false;
        if (!useDamageGate)
        {
            TakeDamage(damage, knockDir, forceX, forceY, magic);
            return true;
        }

        // 0) 완전 무적
        if (IgnoreHit) return false;

        // 1) 동일 프레임 중복 차단
        int frame = Time.frameCount;
        if (gateSameFrame && frame == _lastDamageFrame) return false;

        // 2) i-frame 시간창
        float now = Time.time;
        if (now < _invincibleUntil) return false;

        // 3) (선택) 같은 소스 토큰 차단
        if (gateBySourceToken && sourceToken != 0 && sourceToken == _lastSourceToken) return false;

        // ---- 승인 표식 기록 ----
        _lastDamageFrame = frame;
        _lastSourceToken = sourceToken;
        _invincibleUntil = now + iFrameSeconds;

        // ---- 실제 데미지 적용 ----
        TakeDamage(damage, knockDir, forceX, forceY, magic);

        // ---- i-frame 시작 ----
        IgnoreHitSwitch(true);

        // 적은 내부에서 자동 해제, 플레이어는 외부(애니메이터) 해제
        if (manageIFramesInternally)
        {
            StopCoroutine(nameof(CoEndIFrames));
            StartCoroutine(CoEndIFrames(_invincibleUntil));
        }

        return true;
    }

    // 외부(컷씬/리스폰 등)에서 강제 초기화가 필요할 때
    public void ResetDamageGate()
    {
        _lastDamageFrame = -999999;
        _lastSourceToken = 0;
        _invincibleUntil = -1f;
        // IgnoreHit 해제는 애니메이터/외부에서 수행
    }
    private IEnumerator CoEndIFrames(float until)
    {
        // Time.time 기반으로 i-frame 종료까지 대기
        while (Time.time < until)
            yield return null;

        // 내부 관리일 때만 코드로 해제
        if (manageIFramesInternally)
            IgnoreHitSwitch(false);
    }
    /// <summary>현재 무적 여부</summary>
    public bool IsInvincible => IgnoreHit || Time.time < _invincibleUntil;

    public bool IgnoreMeleeDamage
    {
        get { return ignoreMeleeDamage; }
        private set { ignoreMeleeDamage = value; }
    }
    public bool IgnoreHit
    {
        get { return ignoreHit; }
        private set { ignoreHit = value; }
    }
    public bool Knockback
    {
        get { return knockback; }
        private set { knockback = value; }
    }

    private void Awake()
    {
        if (isPlayer)
        {
            charaterId = DataBase.Instance.playerStats.id;
        }
        else
        {
            SetBaseStats(charaterId, currentLevel);
        }
    }
    private void Start()
    {
        if (isPlayer)
        {
            interval = DataBase.Instance.spRegeneInterval;
            SwitchResenSP(true);
        }
    }
    void OnEnable()
    {
        if (resetGateOnEnable)
        {
            // 게이트 내부 메모리 초기화
            _lastDamageFrame = -999999;
            _lastSourceToken = 0;
            _invincibleUntil = -1f;

            // 코루틴 싸그리 정리 (i-frame 내부 관리가 도는 중 풀링되었을 수 있음)
            StopAllCoroutines();

            // 적처럼 내부에서 i-frame을 관리하는 경우, 재사용 시 무적을 강제로 꺼준다
            if (clearIgnoreHitOnEnable && manageIFramesInternally)
                IgnoreHitSwitch(false);

        }
    }
    void OnDisable()
    {
        // 풀로 돌아갈 때 코루틴 정리 (안 하면 다음 스폰에 뒤늦게 해제가 튀어나올 수 있음)
        StopAllCoroutines();
    }
    // SP리제네레이션 루프를 제어하는 함수
    public void SwitchResenSP(bool _active)
    {
        if (_active)
        {
            coroutine = StartCoroutine(IRegenerateSpLoop());
        }
        else
        {
            if(coroutine != null)
            {
                StopCoroutine(coroutine);
            }
        }
    }
    public void IgnoreDamageSwitch(bool _switch)
    {
        ignoreMeleeDamage = _switch;
    }
    public void IgnoreHitSwitch(bool _switch)
    {
        ignoreHit = _switch;
    }
    public void TakeKnockback(bool _switch)
    {
        knockback = _switch;
    }

    IEnumerator IRegenerateSpLoop()
    {
        float count = 0;
        while (true)
        {
            count += Time.deltaTime;
            if(count > interval)
            {
                if (stats.currentSp < stats.maxSp)
                {
                    float percent = stats.maxSp * 0.01f;
                    stats.currentSp = (stats.currentSp + (int)Mathf.Round(percent));
                    DataBase.Instance.playerStats.currentSp = stats.currentSp;
                    count = 0;
                }
            }
            yield return null;
        }
    }
    public void SetBaseStats(int _id, int _level)
    {
        // csv 데이터대로 우선 기본 스탯을 갱신
        //List<Stats> targetIds = Parser.Instance.stats.FindAll(x => x.id == _id);
        //Stats targetStat = targetIds.Find(x => x.level == _level);
        if(Parser.Instance.statsDict.TryGetValue((_id ,_level) , out Stats statData))
        {
            stats.atk = statData.atk;
            stats.def = statData.def;
            stats.maxHp = statData.maxHp;
            stats.maxSp = statData.maxSp;
            // Always scale freshly copied CSV values, including pooled enemies.
            if (!isPlayer && TryGetComponent<EnemyController>(out _))
            {
                GameDifficulty difficulty = DataBase.Instance != null
                    ? DataBase.Instance.CurrentDifficulty : GameDifficulty.Normal;
                stats.maxHp = DifficultySettings.ScaleMaxHp(statData.maxHp, difficulty);
                stats.atk = DifficultySettings.ScaleAttack(statData.atk, difficulty);
            }
            FullHealNotPlayer();
        }

    }

    private const float DefenseConstantK = 100f;

    public int DamageCaculator(int _atk, int _def, bool _magic, bool _body)
    {
        float effectiveDef = Mathf.Max(0f, _def);
        if (_magic)
        {
            // 마법이면 방어력 절반 적용
            effectiveDef *= 0.5f;
        }

        float mitigation = DefenseConstantK / (DefenseConstantK + effectiveDef);
        float rawDamage = Mathf.Max(0f, _atk) * mitigation;

        if (_body)
        {
            // 몸통 접촉 기본 배율 유지 (적별 세부 조정은 Track 3 사용자 담당)
            rawDamage *= 0.5f;
        }

        int damage = Mathf.RoundToInt(rawDamage);
        return Mathf.Max(1, damage);
    }

    public void TakeDamage(int _damage, Vector2 _knockDir, float _forceX, float _forceY, bool _magic)
    {
        if (ignoreHit || (isPlayer && LoadingSceneController.ProtectArrival))
        {
            return;
        }
        if (!ignoreMeleeDamage || _magic)
        {
            // 데미지 체크용
            damaged = true;
            knockbackDirection = _knockDir;
            knockbackPowerX = _forceX;
            knockbackPowerY = _forceY;
            if (isPlayer && _damage > 0 && stats.currentHp > 0) BibleRuntime.Harm(this);
            int _curHp = stats.currentHp - _damage;
            if (_curHp <= 0)
            {
                damaged = true;
                stats.currentHp = 0;
                DamageDisplay(_damage);
                if (isPlayer)
                {
                    DataBase.Instance.PlayerDead();
                }
            }
            else
            {
                damaged = true;
                stats.currentHp = _curHp;
                DamageDisplay(_damage);
                if (isPlayer)
                {
                    DataBase.Instance.playerStats.currentHp = stats.currentHp;
                }
            }
        }
        if (ignoreMeleeDamage && blockDisplay && !_magic)
        {
            var damageDisplay = ObjectPoolManager.instance.GetGo("Blocked", damageNumPos.position);
            if (damageDisplay != null)
            {
                damageDisplay.TryGetComponent(out DamageDisplay damageText);
                damageText.FadeOut();
            }
        }
    }

    private void DamageDisplay(int _damage)
    {
        var damageDisplay = ObjectPoolManager.instance.GetGo("DamageNumber", damageNumPos.position);
        if (damageDisplay != null)
        {
            damageDisplay.TryGetComponent(out DamageDisplay damageText);
            damageText.text.SetText(ToSpriteTag(_damage));
            damageText.FadeOut();
        }
    }


    private string ToSpriteTag(int value)
    {
        if (value <= 0) return "<sprite name=\"num_0\">"; // 0 고정

        var s = value.ToString();
        System.Text.StringBuilder sb = new();

        for (int i = 0; i < s.Length; i++)
        {
            int idx = s[i] - '0'; // 0~9
            sb.Append("<sprite name=\"num_").Append(idx).Append("\">");
        }

        return sb.ToString();
    }
    public void FullHealNotPlayer()
    {
        stats.currentHp = stats.maxHp;
        stats.currentSp = stats.maxSp;
    }
}
