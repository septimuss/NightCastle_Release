using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochDash : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        if(entry.controller.inputmove != 0f)
        {
            entry.controller.Rotation();
        }
        entry.controller.DashStart();
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.controller.dashing = false;
        entry.controller.DashEnd();
    }
}
