using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourGroundEnemyPatrol : StateMachineBehaviour
{
    private BehaviourEnemyEntry entry;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry = animator.GetBehaviour<BehaviourEnemyEntry>();
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        entry.blockCheck.BlockedCheck();
        entry.blockCheck.CliffCheck();
        if (entry.groundCheck.grounded)
        {
            if (entry.sightCheck.target != null)
            {
                animator.SetBool("tracking", true);
            }
            else
            {
                if (entry.blockCheck.blocked || entry.blockCheck.cliff)
                {
                    entry.enemyController.Rotation();
                }
                entry.enemyController.ChangeVelocity(1f);
            }
        }
        else
        {
            entry.enemyController.ChangeVelocity(0f);
        }
    }
}
