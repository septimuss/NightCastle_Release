using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class LilithIdle : StateMachineBehaviour
{
    [SerializeField] float maxTime;
    [SerializeField] float minTime;
    [SerializeField] private float attackRange;
    private float timer;
    private bool rage;
    private EnemyController enemyController;
    private Transform playerPos;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (enemyController == null)
        {
            animator.transform.parent.TryGetComponent(out enemyController);
        }
        if (enemyController.statsManager.stats.currentHp < enemyController.statsManager.stats.maxHp * 0.5 && !rage)
        {
            animator.SetTrigger("barrier");
            rage = true;
            return;
        }
        timer = Random.Range(minTime, maxTime);
        playerPos = DataBase.Instance.playerController.transform;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            Vector3 attackRangeCheck = playerPos.position - animator.transform.parent.position;
            float sqrLen = attackRangeCheck.sqrMagnitude;
            if (sqrLen < attackRange * attackRange)
            {
                int random = Random.Range(0, 2);
                if (random == 0)
                {
                    animator.SetTrigger("thunder");
                }
                else
                {
                    animator.SetTrigger("charge");
                }
            }
            else
            {
                int random = Random.Range(0, 2);
                if (random == 0)
                {
                    animator.SetTrigger("minion");
                }
                else
                {
                    animator.SetTrigger("beam");
                }
            }
            timer = maxTime;
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
