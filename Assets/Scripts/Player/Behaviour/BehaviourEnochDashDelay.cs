using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BehaviourEnochDashDelay : StateMachineBehaviour
{
    private BehaviourEnochEntry entry;
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (entry == null)
        {
            entry = animator.GetBehaviour<BehaviourEnochEntry>();
        }
        entry.controller.dashDelay = true;
    }
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        entry.controller.dashDelay = false;
    }
}
