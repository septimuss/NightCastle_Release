using UnityEngine;

public class BehaviourElfArcherAttack : StateMachineBehaviour
{
    [Header("Fallback / Legacy Attack Setting")]
    public int bulletId = 1;
    public float cooltime;
    public float velocityX;
    public float velocityY;
    [Tooltip("레벨별 delay override가 꺼져 있을 때 사용하는 기본 대기시간입니다.")]
    public float postAttackDelay;

    [Header("Level Attack Settings")]
    [SerializeField] private LevelAttackSetting level1AttackSetting = new LevelAttackSetting();
    [SerializeField] private LevelAttackSetting level2AttackSetting = new LevelAttackSetting();
    [SerializeField] private LevelAttackSetting level3AttackSetting = new LevelAttackSetting();
    [SerializeField] private LevelAttackSetting level4AttackSetting = new LevelAttackSetting();

    [Header("Transition After Attack")]
    [SerializeField] private string nextStateTrigger = "idle";
    [Tooltip("공격 모션이 끝났다고 판단할 normalized time입니다. 1이면 애니메이션 1회 재생 완료 후 delay를 시작합니다.")]
    [SerializeField] private float attackEndNormalizedTime = 1f;

    private float timer;
    private float delayTimer;
    private EnemyCombat enemyCombat;
    private BehaviourEnemyEntry entry;
    private bool fired;
    private bool delayStarted;
    private bool transitionRequested;
    private ResolvedAttackSetting currentAttackSetting;

    [System.Serializable]
    public class LevelAttackSetting
    {
        [Tooltip("켜면 해당 레벨에서는 Fallback 값 대신 아래 bulletId / cooltime / velocityX / velocityY 값을 사용합니다.")]
        public bool useOverride;
        public int bulletId = 1;
        public float cooltime;
        public float velocityX;
        public float velocityY;

        [Tooltip("켜면 해당 레벨에서는 Fallback postAttackDelay 대신 아래 postAttackDelay 값을 사용합니다.")]
        public bool useDelayOverride;
        [Tooltip("공격 모션 종료 후 다음 스테이트 trigger를 호출하기 전까지 대기할 시간입니다.")]
        public float postAttackDelay;
    }

    private struct ResolvedAttackSetting
    {
        public int bulletId;
        public float cooltime;
        public float velocityX;
        public float velocityY;
        public float postAttackDelay;

        public ResolvedAttackSetting(int bulletId, float cooltime, float velocityX, float velocityY, float postAttackDelay)
        {
            this.bulletId = bulletId;
            this.cooltime = cooltime;
            this.velocityX = velocityX;
            this.velocityY = velocityY;
            this.postAttackDelay = postAttackDelay;
        }
    }

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        CacheReferences(animator);

        currentAttackSetting = GetCurrentAttackSetting();
        timer = currentAttackSetting.cooltime;
        delayTimer = 0f;
        fired = false;
        delayStarted = false;
        transitionRequested = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!fired)
        {
            if (timer <= 0f)
            {
                FireRangeAttack(animator);
                fired = true;
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }

        if (!fired || transitionRequested)
        {
            return;
        }

        if (stateInfo.normalizedTime < attackEndNormalizedTime)
        {
            return;
        }

        if (!delayStarted)
        {
            delayStarted = true;
            delayTimer = Mathf.Max(0f, currentAttackSetting.postAttackDelay);
        }

        if (delayTimer <= 0f)
        {
            RequestNextState(animator);
        }
        else
        {
            delayTimer -= Time.deltaTime;
        }
    }

    private void CacheReferences(Animator animator)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }

        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
        }

        if (enemyCombat == null && entry != null && entry.enemyController != null)
        {
            enemyCombat = entry.enemyController.enemyCombat;
        }
    }

    private void FireRangeAttack(Animator animator)
    {
        if (enemyCombat == null)
        {
            return;
        }

        float direction = animator.transform.parent != null
            ? animator.transform.parent.localScale.x
            : animator.transform.localScale.x;

        enemyCombat.RangeAttack(
            currentAttackSetting.bulletId,
            0,
            direction,
            currentAttackSetting.velocityX,
            currentAttackSetting.velocityY
        );
    }

    private void RequestNextState(Animator animator)
    {
        transitionRequested = true;

        if (!string.IsNullOrEmpty(nextStateTrigger))
        {
            animator.SetTrigger(nextStateTrigger);
        }
    }

    private ResolvedAttackSetting GetCurrentAttackSetting()
    {
        LevelAttackSetting levelSetting = GetLevelAttackSetting(GetCurrentLevel());

        int resolvedBulletId = bulletId;
        float resolvedCooltime = cooltime;
        float resolvedVelocityX = velocityX;
        float resolvedVelocityY = velocityY;
        float resolvedPostAttackDelay = postAttackDelay;

        if (levelSetting != null)
        {
            if (levelSetting.useOverride)
            {
                resolvedBulletId = levelSetting.bulletId;
                resolvedCooltime = levelSetting.cooltime;
                resolvedVelocityX = levelSetting.velocityX;
                resolvedVelocityY = levelSetting.velocityY;
            }

            if (levelSetting.useDelayOverride)
            {
                resolvedPostAttackDelay = levelSetting.postAttackDelay;
            }
        }

        return new ResolvedAttackSetting(
            resolvedBulletId,
            resolvedCooltime,
            resolvedVelocityX,
            resolvedVelocityY,
            resolvedPostAttackDelay
        );
    }

    private LevelAttackSetting GetLevelAttackSetting(int level)
    {
        if (level >= 4)
        {
            return level4AttackSetting;
        }

        switch (level)
        {
            case 1:
                return level1AttackSetting;

            case 2:
                return level2AttackSetting;

            case 3:
                return level3AttackSetting;

            default:
                return null;
        }
    }

    private int GetCurrentLevel()
    {
        if (entry != null && entry.statsManager != null)
        {
            return entry.statsManager.currentLevel;
        }

        return 1;
    }
}