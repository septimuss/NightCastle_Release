using System.Threading;
using UnityEngine;

public class BehaviourEnemySummon : StateMachineBehaviour
{
    [Header("Summon Settings")]
    [SerializeField] private bool preCleanUp = false;
    [SerializeField] private int[] dataIndex;
    [SerializeField] private float delayTime = 0.1f;
    [Header("Limit")]
    [SerializeField] private bool useLimit = false;
    [SerializeField] private int maxCount = 0;

    private EnemySummoner enemySummoner;
    private float timer;
    public static int count;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(enemySummoner == null)
        {
            animator.transform.parent.TryGetComponent(out enemySummoner);
        }
        if (preCleanUp)
        {
            enemySummoner.CleanupSummonedEnemies();
        }
        timer = delayTime;

    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (timer < 0)
        {
            timer = 999f;
            if (enemySummoner != null && dataIndex != null)
            {
                foreach (var idx in dataIndex)
                {
                    if (useLimit)
                    {
                        enemySummoner.SummonEnemiesWithLimit(idx, maxCount);
                    }
                    else
                    {
                        enemySummoner.SummonEnemiesByIndex(idx);
                    }
                }
            }
            count++;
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
