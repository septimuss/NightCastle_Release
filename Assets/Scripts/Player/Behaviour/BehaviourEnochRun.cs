using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BehaviourEnochRun : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    private Vector2 angle = new Vector2(0.71f, 0.71f);
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.controller.Rotation();
        entry.controller.jumpable = true;
        animator.SetBool("sitdown", false);
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry.controller.inputmove != 0)
        {
            entry.controller.Rotation();
            entry.body.linearVelocity = Vector2.zero;
            if (entry.groundCheck.isSlope)
            {
                entry.body.linearVelocity = entry.controller.inputmove * entry.controller.moveSpeed * entry.groundCheck.per * -1f;
            }
            else
            {
                entry.body.linearVelocity = new Vector2(entry.controller.inputmove * entry.controller.moveSpeed, 0f);
            }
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
