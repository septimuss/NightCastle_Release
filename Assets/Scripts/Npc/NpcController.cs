using Asset.Scripts.Manager;
using System.Collections;
using UnityEngine;


public class NpcController : MonoBehaviour
{
    [Header("From Sight : For Check")]
    public Collider2D target;

    [Header("Setting")]
    [SerializeField] public bool autoStart; //자동으로 웨이브 모드 돌입
    [SerializeField] public bool useHpBar;
    [SerializeField] private float hpBarDisplayDelay;
    [SerializeField] private float moveSpeed;
    [SerializeField] private bool pray;

    private StatsManager statsManager;
    private Animator animator;
    private FXManager effect;
    private Rigidbody2D rid;
    private BlockCheck blockCheck;
    [HideInInspector] public NpcCombat combat;

    [HideInInspector] public float moveDir;
    [HideInInspector] public bool startBattle = false;
    private bool dead = false;
    private bool isMove;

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
        if (transform.GetChild(0).TryGetComponent(out Animator _animator))
        {
            animator = _animator;
        }
        if (transform.GetChild(0).TryGetComponent(out FXManager _effect))
        {
            effect = _effect;
        }
        if (transform.GetChild(0).TryGetComponent(out NpcCombat _combat))
        {
            combat = _combat;
        }
    }
    private void Start()
    {
        if (pray)
        {
            NPCAnimatorSetBool("pray", true);
        }
        moveDir = gameObject.transform.localScale.x;
    }
    private void OnEnable()
    {
        moveDir = gameObject.transform.localScale.x;
        if (autoStart)
        {
            StartWave();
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
        if (isMove)
        {
            blockCheck.BlockedCheck();
            blockCheck.CliffCheck();
            if (blockCheck.blocked || blockCheck.cliff)
            {
                Rotation();
            }
        }
    }
    public void SightCheck()
    {
        if (target != null)
        {
            float distanceX = Mathf.Abs(target.transform.position.x - transform.position.x);
            float distanceY = Mathf.Abs(target.transform.position.y - transform.position.y);
            float dir = Mathf.Sign(target.transform.position.x - transform.position.x);

            if (!Mathf.Approximately(dir, transform.localScale.x))
            {
                Rotation();
            }
        }
    }
    public void Move()
    {
        isMove = true;
        animator.SetBool("run", true);
        rid.linearVelocity = new Vector2(moveDir * moveSpeed, 0f);
    }
    public void StopMove()
    {
        isMove = false;
        animator.SetBool("run", false);
        rid.linearVelocity = new Vector2(0f, 0f);
    }
    public void Rotation()
    {
        float x = transform.localScale.x;
        moveDir = x * -1f;
        transform.localScale = new Vector3(moveDir, 1f, 1f);
    }
    public void NPCMoveToPosition(Transform _target)
    {
        StartCoroutine(MoveToPosition(_target));
    }
    private IEnumerator MoveToPosition(Transform _target)
    {
        float dir = Mathf.Sign(_target.transform.position.x - transform.position.x);
        if (!Mathf.Approximately(dir, transform.localScale.x))
        {
            Rotation();
        }
        while (Vector2.Distance(transform.position, _target.position) >= 0.1f)
        {
            Move();
            yield return null;
        }
        StopMove();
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
        if(statsManager.stats.currentHp <= 0 && !dead)
        {
            dead = true;
            useHpBar = false;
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
        gameObject.SetActive(false);
        statsManager.SetBaseStats(statsManager.charaterId, statsManager.currentLevel);
    }
}
