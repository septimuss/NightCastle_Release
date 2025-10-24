using UnityEngine;

public class BehaviourBeholderIdle : StateMachineBehaviour
{
    [SerializeField] private float idleTime;
    [SerializeField] private int randMax; // 이 값이 크면 공격 빈도가 줄어든다.
    private BehaviourEnemyEntry entry;
    private EnemyCombat enemyCombat;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        if (enemyCombat == null)
        {
            enemyCombat = animator.GetComponent<EnemyCombat>();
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
                if (result == 0)
                {
                    //enemyCombat.Laser(true, entry.sightCheck.target.transform);
                    animator.SetTrigger("attack");
                }
                else if (result > 0)
                {
                    animator.SetTrigger("tracking");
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
