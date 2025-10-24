using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourDevilFaceIdle : StateMachineBehaviour
{
    [HideInInspector] public EnemySightCheck sight;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(sight == null)
        {
            sight = animator.GetComponentInChildren<EnemySightCheck>();
        }
        animator.ResetTrigger("warning");
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(sight.target != null)
        {
            animator.SetTrigger("warning");
        }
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
