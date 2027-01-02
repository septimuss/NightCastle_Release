using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochIdle : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    public float castStartDelay;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.body.linearVelocity = new Vector2(0f, 0f);
        entry.controller.jumpable = true;
        entry.controller.HasEnteredArrivalIdle = true;
        castStartDelay = 0f;
    }
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator.GetBool("cast"))
        {
            castStartDelay += Time.deltaTime;
            animator.SetFloat("castdelay", castStartDelay);
        }
        else
        {
            animator.SetFloat("castdelay", castStartDelay);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetFloat("castdelay", castStartDelay);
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
