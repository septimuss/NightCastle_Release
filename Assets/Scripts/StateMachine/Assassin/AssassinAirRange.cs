using UnityEngine;

public class AssassinAirRange : StateMachineBehaviour
{
    [Header("필살기 설정")]
    [SerializeField] private bool useSpecial;
    [SerializeField] private int startId;
    [SerializeField] private float projectileSpeed;
    [Header("일반 공격 설정")]
    [SerializeField] private int bulletId;
    [SerializeField] private bool useRandom;
    [Header("발사체 쏘는 방향")]
    [SerializeField] private bool straight;
    [SerializeField] private bool top;
    [SerializeField] private bool down;
    [Header("발사체 쏘는 타이밍")]
    [SerializeField] private float readyTime;
    private float timer;
    private EnemyCombat combat;
    private BehaviourEnemyEntry entry;
    private Transform playerPos;
    private int id;
    private float x;
    private float y;
    private float dir;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (animator.TryGetComponent(out EnemyCombat _combat))
        {
            combat = _combat;
        }
        if (useRandom)
        {
            bulletId = Random.Range(0, 4);
        }
        if (entry.sightCheck.target != null)
        {
            playerPos = entry.sightCheck.target.transform;
        }
        if (entry.enemyController.transform.localScale.x == -1)
        {
            entry.enemyController.Rotation();
        }
        timer = readyTime;
        id = startId;
        x = projectileSpeed;
        y = projectileSpeed;
        dir = 1f;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (playerPos != null && timer > 0 && !useSpecial)
        {
            entry.enemyController.TrackingTarget(playerPos);
        }
        if (timer <= 0)
        {
            if (useSpecial)
            {
                CoroutineUtil.ExecuteMethodRepeatedly(RangeAttackRepeat, 0.1f, 5);
            }
            else
            {
                if (straight)
                {
                    combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, 0f);
                }
                if (top)
                {
                    combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, 10f);
                }
                if (down)
                {
                    combat.RangeAttack(bulletId, 0, animator.transform.parent.localScale.x, 10f, -10f);
                }
            }
            timer = stateInfo.length;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {

    }

    private void RangeAttackRepeat()
    {
        combat.RangeAttack(id, 0, dir, x, y);
        id = id + 1;
        x = x + 5f;
    }
}
