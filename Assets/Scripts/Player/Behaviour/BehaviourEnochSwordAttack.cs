using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochSwordAttack : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    public int projectileIndex;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        if (entry.controller.TryGetComponent(out BibleRuntime runtime)) runtime.Reveal("weapon");
        entry.controller.inputattack = true;
        entry.body.linearVelocity = new Vector2(0f, 0f);
        if (animator.GetLayerWeight(1) > 0)
        {
            animator.SetBool("secondAttack", false);
        }
        else if (animator.GetLayerWeight(2) > 0)
        {
            animator.SetBool("secondAttack", false);
        }
        else
        {
            animator.SetBool("secondAttack", true);
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.ResetTrigger("attack");
        entry.controller.inputattack = false;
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
