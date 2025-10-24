using UnityEngine;

public class BehaviourPlentWakeUp : StateMachineBehaviour
{
    public float timer;
    private float count;
    private BehaviourEnemyEntry entry;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        count = timer;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (count <= 0)
        {
            if (entry.sightCheck.target == null)
            {
                animator.SetBool("wakeup", false);
            }
            else
            {
                animator.SetBool("attack", true);
            }
        }
        else
        {
            count -= Time.deltaTime;
        }

    }
}
