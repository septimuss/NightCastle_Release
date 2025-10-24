using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrapSightCheck : StateMachineBehaviour
{
    TrapSight sight;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        sight = animator.GetComponentInParent<TrapSight>();
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(sight != null)
        {
            if (sight.triggered)
            {
                animator.SetBool("checking", true);
            }
            else
            {
                animator.SetBool("checking", false);
            }
        }
    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}
}
