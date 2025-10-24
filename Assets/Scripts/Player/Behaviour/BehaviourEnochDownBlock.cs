using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochDownBlock : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.controller.damaged = true;
        animator.SetBool("downBlock", true);
        // 점프어택 true는 점프어택 중에만 판정 코드가 있음
        animator.SetBool("jumpAttack", true);
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.ResetTrigger("attack");
        animator.SetBool("downBlock", false);
        animator.SetBool("jumpAttack", false);
        entry.controller.damaged = false;
    }
}
