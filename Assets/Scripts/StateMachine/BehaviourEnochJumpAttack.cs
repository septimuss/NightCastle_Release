using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourEnochJumpAttack : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    private float timer;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        animator.SetBool("jumpAttack", true);
        timer = animator.GetCurrentAnimatorStateInfo(0).length;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(timer <= 0)
        {
            animator.SetBool("jumpAttack", false);
        }
        else
        {
            timer -= Time.deltaTime;
        }
        if (entry.controller.inputmove != 0)
        {
            entry.body.linearVelocity = new Vector2(entry.controller.inputmove * entry.controller.moveSpeed, entry.body.linearVelocity.y);
        }
        else
        {
            entry.body.linearVelocity = new Vector2(0f, entry.body.linearVelocity.y);
        }
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.ResetTrigger("attack");
        animator.SetBool("jumpAttack", false);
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
