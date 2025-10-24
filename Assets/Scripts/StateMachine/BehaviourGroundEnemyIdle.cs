using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourGroundEnemyIdle : StateMachineBehaviour
{
    public string tracking = "tracking";
    public string patrol = "patrol";
    private BehaviourEnemyEntry entry;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnemyEntry>();
        }
    }


    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.groundCheck.GroundChecking();
        if (entry.groundCheck.grounded)
        {
            if (entry.sightCheck.target != null)
            {
                animator.SetBool(tracking, true);
            }
            else
            {
                animator.SetBool(patrol, true);
            }
        }

    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        
    }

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
