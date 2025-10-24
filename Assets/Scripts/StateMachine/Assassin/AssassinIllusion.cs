using UnityEngine;

public class AssassinIllusion : StateMachineBehaviour
{
    [Header("TeleportPos")]
    [SerializeField] private Vector2 right;
    [SerializeField] private Vector2 left;
    [SerializeField] private Vector2 center;
    [Header("Illusion Duration")]
    [SerializeField] private float minDuration;
    [SerializeField] private float maxDuration;
    [Header("근접 공격 발동 거리")]
    [SerializeField] private float attackRange;
    private BehaviourEnemyEntry entry;
    private EnemySummoner enemySummoner;
    private EnemySpecialMove specialMove;
    private bool moveStarted = false;
    private float duration;
    private int chp;
    private Vector2 selfPos;
    private Transform playerPos;

    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (enemySummoner == null)
        {
            enemySummoner = animator.transform.parent.GetComponent<EnemySummoner>();
        }
        if (specialMove == null)
        {
            specialMove = animator.transform.parent.GetComponent<EnemySpecialMove>();
        }
        selfPos = VectorUtils.GetClosest(animator.transform.parent.position, right, left, center);
        if (selfPos == right)
        {
            enemySummoner.SummonEnemiesByIndex(1);
            enemySummoner.SummonEnemiesByIndex(2);
        }
        else if (selfPos == left)
        {
            enemySummoner.SummonEnemiesByIndex(0);
            enemySummoner.SummonEnemiesByIndex(2);
        }
        else
        {
            enemySummoner.SummonEnemiesByIndex(0);
            enemySummoner.SummonEnemiesByIndex(1);
        }
        playerPos = entry.sightCheck.target.transform;
        moveStarted = false;
        duration = Random.Range(minDuration, maxDuration);
        specialMove.StartHold(duration);
        chp = entry.statsManager.stats.currentHp;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (chp != entry.statsManager.stats.currentHp)
        {
            animator.SetTrigger("damaged");
        }
        Vector3 attackRangeCheck = playerPos.position - animator.transform.position;
        float sqrLen = attackRangeCheck.sqrMagnitude;
        if (sqrLen < attackRange * attackRange)
        {
            animator.SetTrigger("melee");
        }
        if (specialMove.IsMoving)
        {
            moveStarted = true;
        }
        else if (moveStarted) // 이동이 시작되었다가 끝난 경우에만
        {
            animator.SetTrigger("jump");
            moveStarted = false; // 중복 실행 방지
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        enemySummoner.CleanupSummonedEnemies();
        specialMove.StopMove();
        moveStarted = false;
    }
}
