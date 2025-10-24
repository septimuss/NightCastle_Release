using UnityEngine;

public class BehaviourWingSkullTracking : StateMachineBehaviour
{
    [SerializeField] private float minTimer;
    [SerializeField] private float maxTimer;

    private BehaviourEnemyEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        entry.enemyController.StartFlyingPatrol();
        timer = Random.Range(minTimer, maxTimer);
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target == null | timer <= 0f)
        {
            timer = maxTimer;
            int random = Random.Range(0, 2);
            entry.enemyController.StopFlyingPatrol();
            if (random == 0)
            {
                animator.SetTrigger("tracking");
            }
            else
            {
                animator.SetTrigger("idle");
            }
        }
        else
        {
            timer -= Time.deltaTime;
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.enemyController.ResetCurrentSpeed();
    }
}
