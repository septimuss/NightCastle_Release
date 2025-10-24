using UnityEngine;

public class BehaviourWingSkullIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    [SerializeField] private int randMax; // 이 값이 크면 공격 빈도가 줄어든다.
    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = idleTime;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target)
        {
            entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
            if (timer < 0f)
            {
                int result = Random.Range(0, randMax);
                if (result > 0)
                {
                    animator.SetBool("tracking", true);
                }
                else if (result == 0)
                {
                    animator.SetTrigger("attack");
                }
                else
                {
                    timer = idleTime;
                }
            }
            else
            {
                timer -= Time.deltaTime;
            }
        }
    }
}
