using UnityEngine;

public class BehaviourPigIdle : StateMachineBehaviour
{
    public float minTimer;
    public float maxTimer;
    private float timer;
    public float attackRange;
    private BehaviourEnemyEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
        timer = Random.Range(minTimer, maxTimer);
        entry.rigidbody.linearVelocity = new Vector2(0f, 0f);
        entry.enemyController.superArmor = false;
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.sightCheck.target != null)
        {
            entry.enemyController.TrackingTarget(entry.sightCheck.target.transform);
            if (timer <= 0)
            {
                timer = 99f;
                animator.SetTrigger("dash");
            }
            else
            {
                timer -= Time.deltaTime;
            }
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
